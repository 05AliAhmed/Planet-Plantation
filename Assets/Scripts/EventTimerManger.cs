using TMPro;
using UnityEngine;

// Shows the countdown to the next nature event, e.g. "Timer before next event: 0:45".
// While an event is playing out it shows the "event in progress" text instead.
// Put this on a TMP text object (or assign one). It reads NatureManager each frame.
public class EventTimerDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;                          // leave empty to use the TMP text on this object
    [SerializeField] private string countdownLabel = "Timer before next event: ";
    [SerializeField] private string eventLabel = "Event in progress!";

    private bool hasShown;
    private bool lastInProgress;
    private int lastSeconds = -1;

    private void Awake()
    {
        if (timerText == null) timerText = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        NatureManager nature = NatureManager.Instance;
        if (nature == null || timerText == null) return;

        bool inProgress = nature.EventInProgress;
        int seconds = Mathf.CeilToInt(nature.TimeUntilNextEvent);

        // only rewrite the text when something visible changed (once per second)
        if (hasShown && inProgress == lastInProgress && (inProgress || seconds == lastSeconds)) return;
        hasShown = true;
        lastInProgress = inProgress;
        lastSeconds = seconds;

        timerText.text = inProgress ? eventLabel : countdownLabel + Format(seconds);
    }

    // 65 -> "1:05", 9 -> "0:09"
    private static string Format(int totalSeconds)
    {
        int m = totalSeconds / 60;
        int s = totalSeconds % 60;
        return m + ":" + s.ToString("00");
    }
}
