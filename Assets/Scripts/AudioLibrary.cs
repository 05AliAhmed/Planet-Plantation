using System;
using UnityEngine;

// The list of sounds the game can play.
// Add new sounds at the END of this list, otherwise sounds already assigned in the Inspector change.
public enum Sfx { ButtonClick, Cancel, TreePlace, TreeRemove, Error }

// One asset that holds every audio clip. Create it with  Assets > Create > Game > Audio Library
// and save it as   Assets/Resources/AudioLibrary.asset   (the name and the Resources folder matter:
// AudioManager finds it there by itself, so nothing needs to be added to any scene).
[CreateAssetMenu(menuName = "Game/Audio Library", fileName = "AudioLibrary")]
public class AudioLibrary : ScriptableObject
{
    [Serializable]
    public class SfxEntry
    {
        public Sfx sound;
        [Tooltip("Clips for this sound. With several clips, one is picked at random each time.")]
        public AudioClip[] clips;
        [Range(0.01f, 1f)] public float volume = 1f;
        [Tooltip("Random pitch between these two values each time. 1 and 1 = never changes.")]
        public Vector2 pitchRange = new Vector2(1f, 1f);
        [Tooltip("Ignore a repeat of this sound within this many seconds.")]
        public float minInterval = 0.05f;
    }

    [Serializable]
    public class SceneMusic
    {
        [Tooltip("The scene's name exactly as in Build Settings, e.g. Meadow_1")]
        public string scene;
        [Tooltip("Leave empty for silence in this scene.")]
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Music")]
    [Tooltip("Plays in every scene that has no entry in Scene Music.")]
    public AudioClip defaultMusic;
    [Range(0f, 1f)] public float defaultMusicVolume = 1f;
    [Tooltip("Crossfade time when the track changes between scenes.")]
    public float fadeSeconds = 1f;
    [Tooltip("Optional: a different track for specific scenes. The same track in two scenes keeps playing without restarting.")]
    public SceneMusic[] sceneMusic;

    [Header("Sound effects (one entry per sound)")]
    public SfxEntry[] sfx;
}