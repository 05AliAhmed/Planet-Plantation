using UnityEngine;

public static class GameState
{
    public static bool PanelOpen;   // set by UIManager
    public static bool Placing;     // set by PlacementSys
    public static bool IsPaused => PanelOpen || Placing;
    public static bool TutorialBlocking;       // a highlight is showing: no camera panning, zooming or tapping through it
    public static bool TutorialHoldsEvents;    // nature events stay off
}