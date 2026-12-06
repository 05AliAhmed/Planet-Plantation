using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The two settings: music on/off and back to the level menu.
// Put this on an object that is ALWAYS active (e.g. the UI object), NOT on the settings
// panel, so the saved music setting is applied when the level starts, not when the panel opens.
public class SettingsMenu : MonoBehaviour
{
    private const string MusicKey = "MusicOn";

    [SerializeField] private Toggle musicToggle;          // your Music_tgl
    [SerializeField] private AudioSource bgm;             // the background music AudioSource
    [SerializeField] private int levelMenuSceneIndex = 1; // Build Settings index of your level menu scene

    private void Start()
    {
        bool musicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;    // remembered between sessions, default on
        musicToggle.SetIsOnWithoutNotify(musicOn);
        musicToggle.onValueChanged.AddListener(OnMusicToggled);
        ApplyMusic(musicOn);
    }

    private void OnDestroy()
    {
        if (musicToggle != null) musicToggle.onValueChanged.RemoveListener(OnMusicToggled);
    }

    private void OnMusicToggled(bool isOn)
    {
        PlayerPrefs.SetInt(MusicKey, isOn ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMusic(isOn);
    }

    private void ApplyMusic(bool isOn)
    {
        if (bgm == null) return;
        if (isOn)
        {
            bgm.UnPause();                          // resume if it was paused...
            if (!bgm.isPlaying) bgm.Play();         // ...or start if it never played
        }
        else
        {
            bgm.Pause();
        }
    }

    // Hook this to the Level Menu button's OnClick.
    public void GoToLevelMenu()
    {
        SaveSystem.Save();                 // new
        GameState.PanelOpen = false;
        GameState.Placing = false;
        SceneManager.LoadScene(levelMenuSceneIndex);
    }


}