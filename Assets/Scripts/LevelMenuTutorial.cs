using UnityEngine;

// The tutorial's first step, in the LEVEL MENU scene: the Meadow land bobs in size so the player knows
// where to tap. It only runs while the tutorial hasn't started (stage 0). A Skip button ends the tutorial.
// Tapping Meadow works as before (TapRaycast1). Meadow's TutorialManager takes over from there.
// The bobbing itself is done by the land's LandHighlight component.
public class LevelMenuTutorial : MonoBehaviour
{
    [Header("What bobs")]
    [Tooltip("The Meadow land IN THE SCENE (not a prefab asset from the Project window). It needs a LandHighlight component.")]
    [SerializeField] private LandHighlight meadowLand;

    [Header("Bob")]
    [SerializeField] private float minScale = 1f;       // multiplier of the land's original scale
    [SerializeField] private float maxScale = 1.06f;
    [SerializeField] private float bobSpeed = 2.5f;
    [SerializeField] private float bobLift = 0f;        // optional: also float up/outward while bobbing

    private TutorialUI ui;

    private void Start()
    {
        if (PlayerData.TutorialStage != 0)              // already started, finished or skipped
        {
            enabled = false;
            return;
        }

        ui = new GameObject("TutorialUI").AddComponent<TutorialUI>();
        ui.Init(null, null, 0.7f, Color.yellow);
        ui.SkipClicked += OnSkip;                       // no step is shown: only the Skip button appears

        if (meadowLand == null)
        {
            Debug.LogWarning("LevelMenuTutorial: assign the Meadow land (it needs a LandHighlight component).", this);
            return;
        }
        meadowLand.StartBob(minScale, maxScale, bobSpeed, bobLift);
    }

    private void OnSkip()
    {
        if (meadowLand != null) meadowLand.StopBob();
        PlayerData.TutorialStage = PlayerData.TutorialDone;
        SaveSystem.RequestSave();
        if (ui != null)
        {
            Destroy(ui.gameObject);
            ui = null;
        }
        enabled = false;
    }

    private void OnDestroy()
    {
        if (meadowLand != null) meadowLand.StopBob();
    }
}