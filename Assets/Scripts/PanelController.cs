using UnityEngine;

// Opens and closes one UI panel. Use one per panel (Upgrades, Settings, ...).
// Put it on an object that is ALWAYS active (e.g. the UI object), NOT on the panel itself,
// because the panel gets switched off.
public class PanelController : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject[] closeWhenOpening;   // other panels to hide when this one opens
    [SerializeField] private bool pauseGameWhileOpen = true;  // pauses nature events and tree income
    [SerializeField] private PlacementSys placementSys;

    private void Start()
    {
        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (pauseGameWhileOpen && panel != null && panel.activeSelf)
            GameState.PanelOpen = false;    // don't leave the next scene paused
    }

    public void Open()
    {
        foreach (GameObject go in closeWhenOpening)
            if (go != null) go.SetActive(false);

        panel.SetActive(true);
        if (pauseGameWhileOpen) GameState.PanelOpen = true;
    }

    public void Close()
    {
        panel.SetActive(false);
        if (pauseGameWhileOpen) GameState.PanelOpen = false;
        placementSys.StopPlacement();
    }

    public void Toggle()
    {
        if (panel.activeSelf) Close();
        else Open();
    }
}