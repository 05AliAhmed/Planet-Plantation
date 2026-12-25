using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays all sound effects and the background music.
//  - Starts itself before the first scene and survives scene changes (so music doesn't restart per level).
//  - Reads its clips from Resources/AudioLibrary (see AudioLibrary.cs). No scene setup needed.
//  - Every Button gets a click sound automatically when a scene loads (see ButtonSfx to change one).
// Use:  AudioManager.Play(Sfx.TreePlace);
public class AudioManager : MonoBehaviour
{
    private const string LibraryName = "AudioLibrary";      // Assets/Resources/AudioLibrary.asset
    private const string MusicKey = "MusicVolume";
    private const string SfxKey = "SfxVolume";
    private const int SfxVoices = 8;                        // how many sound effects can overlap

    public static AudioManager Instance { get; private set; }

    public static float MusicVolume { get { return Instance != null ? Instance.musicVolume : 1f; } }
    public static float SfxVolume { get { return Instance != null ? Instance.sfxVolume : 1f; } }

    private AudioLibrary library;
    private readonly Dictionary<Sfx, AudioLibrary.SfxEntry> sfxLookup = new Dictionary<Sfx, AudioLibrary.SfxEntry>();
    private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
    private AudioSource[] sfxSources;
    private int nextSfx;

    private AudioSource[] musicSources;                     // two, so tracks can crossfade
    private int activeMusic;
    private AudioClip currentClip;
    private float currentClipVolume = 1f;
    private bool fading;
    private Coroutine fadeRoutine;
    private bool sceneHandled;

    private float musicVolume = 1f;
    private float sfxVolume = 1f;

    // ---------- startup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        AudioLibrary lib = Resources.Load<AudioLibrary>(LibraryName);
        if (lib == null)
        {
            Debug.LogWarning("AudioManager: no AudioLibrary found, so the game will be silent. " +
                             "Create one with Assets > Create > Game > Audio Library and save it as Assets/Resources/AudioLibrary.");
            return;
        }

        GameObject go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>().Init(lib);
    }

    private void Init(AudioLibrary lib)
    {
        Instance = this;
        library = lib;

        musicVolume = PlayerPrefs.GetFloat(MusicKey, 1f);
        sfxVolume = PlayerPrefs.GetFloat(SfxKey, 1f);

        musicSources = new AudioSource[2];
        for (int i = 0; i < musicSources.Length; i++) musicSources[i] = NewSource(true);

        sfxSources = new AudioSource[SfxVoices];
        for (int i = 0; i < sfxSources.Length; i++) sfxSources[i] = NewSource(false);

        if (lib.sfx != null)
            foreach (AudioLibrary.SfxEntry e in lib.sfx)
                if (e != null) sfxLookup[e.sound] = e;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private AudioSource NewSource(bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;        // 2D sound
        return s;
    }

    private void Start()
    {
        // safety net in case the first sceneLoaded event was missed
        if (!sceneHandled) OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneHandled = true;
        PlayMusicForScene(scene.name);
        HookButtons();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) PlayerPrefs.Save();     // keep the volume settings if the app is closed from the background
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    // ---------- sound effects ----------

    public static void Play(Sfx sound)
    {
        if (Instance != null) Instance.PlaySfx(sound);
    }

    private void PlaySfx(Sfx sound)
    {
        if (sfxVolume <= 0f) return;

        AudioLibrary.SfxEntry e;
        if (!sfxLookup.TryGetValue(sound, out e) || e.clips == null || e.clips.Length == 0) return;

        float now = Time.unscaledTime;
        float last;
        if (lastPlayed.TryGetValue(sound, out last) && now - last < e.minInterval) return;
        lastPlayed[sound] = now;

        AudioClip clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;

        float lo = e.pitchRange.x > 0f ? e.pitchRange.x : 1f;
        float hi = e.pitchRange.y > 0f ? e.pitchRange.y : lo;

        AudioSource src = sfxSources[nextSfx];
        nextSfx = (nextSfx + 1) % sfxSources.Length;

        src.Stop();
        src.clip = clip;
        src.pitch = Random.Range(Mathf.Min(lo, hi), Mathf.Max(lo, hi));
        src.volume = (e.volume > 0f ? e.volume : 1f) * sfxVolume;
        src.Play();
    }

    // Gives every button in the scene a click sound (buttons that already have a ButtonSfx keep theirs).
    private static void HookButtons()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button b in buttons) ButtonSfx.Ensure(b);
    }

    // ---------- music ----------

    private void PlayMusicForScene(string sceneName)
    {
        AudioClip clip = library.defaultMusic;
        float volume = library.defaultMusicVolume;

        if (library.sceneMusic != null)
        {
            foreach (AudioLibrary.SceneMusic m in library.sceneMusic)
            {
                if (m == null || m.scene != sceneName) continue;
                clip = m.clip;
                volume = m.volume;
                break;
            }
        }
        PlayMusic(clip, volume);
    }

    // Normally the scene decides the music. You can also call this yourself (e.g. for a special moment).
    public void PlayMusic(AudioClip clip, float clipVolume)
    {
        currentClipVolume = clipVolume;
        if (clip == currentClip) return;        // same track: keep playing, don't restart

        currentClip = clip;
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(clip));
    }

    private IEnumerator Crossfade(AudioClip clip)
    {
        fading = true;

        AudioSource from = musicSources[activeMusic];
        activeMusic = 1 - activeMusic;
        AudioSource to = musicSources[activeMusic];

        to.Stop();
        to.clip = clip;
        to.volume = 0f;
        if (clip != null) to.Play();

        float fromStart = from.volume;
        float fade = Mathf.Max(0.01f, library.fadeSeconds);
        float t = 0f;
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fade);
            from.volume = Mathf.Lerp(fromStart, 0f, k);
            to.volume = Mathf.Lerp(0f, currentClipVolume * musicVolume, k);
            yield return null;
        }

        from.Stop();
        from.clip = null;
        fading = false;
        fadeRoutine = null;
    }

    private void Update()
    {
        // follows the music slider live
        if (!fading) musicSources[activeMusic].volume = currentClipVolume * musicVolume;
    }

    // ---------- volume (for the settings sliders) ----------

    public static void SetMusicVolume(float value)
    {
        if (Instance == null) return;
        Instance.musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, Instance.musicVolume);
    }

    public static void SetSfxVolume(float value)
    {
        if (Instance == null) return;
        Instance.sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, Instance.sfxVolume);
    }
}