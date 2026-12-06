using UnityEngine;

// Created automatically by SaveSystem (you never add this yourself). It survives scene changes and:
//  - saves every 10 minutes
//  - saves when the app goes to the background (the reliable moment on phones) or quits
//  - performs saves requested with SaveSystem.RequestSave()
public class SaveRunner : MonoBehaviour
{
    private float nextAutosave;

    private void Start()
    {
        nextAutosave = Time.unscaledTime + SaveSystem.AutosaveSeconds;
    }

    private void Update()
    {
        SaveSystem.Tick();

        if (Time.unscaledTime >= nextAutosave)
        {
            nextAutosave = Time.unscaledTime + SaveSystem.AutosaveSeconds;
            SaveSystem.Save();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.Save();
    }

    private void OnApplicationQuit()
    {
        SaveSystem.Save();
    }
}