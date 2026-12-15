using UnityEngine;

// Put this on each land in the LEVEL MENU (the object that has the collider and tag, or its parent).
//  - SetHighlighted(true): the land eases up in size (and optionally lifts) to show it's the selected one.
//  - StartBob(...): used by the tutorial to bob the Meadow land. Both effects combine.
// Scales around the land's own pivot, so keep each land's pivot in its middle.
public class LandHighlight : MonoBehaviour
{
    [Header("Highlight (the land that is currently selected)")]
    [SerializeField] private float highlightScale = 1.08f;     // multiplier of the original scale
    [SerializeField] private float highlightLift = 0f;         // optional: also move up/outward, in the parent's units
    [SerializeField] private Transform planetCenter;           // optional: lift away from this point (empty = lift straight up)
    [SerializeField] private float smoothTime = 0.12f;         // how quickly it eases in and out

    private Vector3 baseScale;
    private Vector3 baseLocalPosition;
    private float amount;              // 0 = normal, 1 = fully highlighted
    private float amountTarget;
    private float amountVelocity;

    // tutorial bob
    private bool bobbing;
    private float bobMin = 1f, bobMax = 1.06f, bobSpeed = 2.5f, bobLift;

    private void Awake()
    {
        baseScale = transform.localScale;
        baseLocalPosition = transform.localPosition;
    }

    private void OnDisable()
    {
        transform.localScale = baseScale;
        transform.localPosition = baseLocalPosition;
    }

    public void SetHighlighted(bool on)
    {
        amountTarget = on ? 1f : 0f;
    }

    public void StartBob(float min, float max, float speed, float lift)
    {
        bobMin = min;
        bobMax = max;
        bobSpeed = speed;
        bobLift = lift;
        bobbing = true;
    }

    public void StopBob()
    {
        bobbing = false;
    }

    private void Update()
    {
        amount = Mathf.SmoothDamp(amount, amountTarget, ref amountVelocity, smoothTime,
                                  Mathf.Infinity, Time.unscaledDeltaTime);

        float bobT = bobbing ? (Mathf.Sin(Time.unscaledTime * bobSpeed) + 1f) * 0.5f : 0f;   // 0..1

        float scale = Mathf.Lerp(1f, highlightScale, amount);
        if (bobbing) scale *= Mathf.Lerp(bobMin, bobMax, bobT);
        transform.localScale = baseScale * scale;

        float lift = highlightLift * amount + (bobbing ? bobLift * bobT : 0f);
        if (!Mathf.Approximately(lift, 0f) || highlightLift != 0f || bobLift != 0f)
            transform.localPosition = baseLocalPosition + LiftDirection() * lift;
    }

    private Vector3 LiftDirection()
    {
        if (planetCenter == null) return Vector3.up;

        Transform parent = transform.parent;
        Vector3 centerLocal = parent != null ? parent.InverseTransformPoint(planetCenter.position) : planetCenter.position;
        Vector3 away = baseLocalPosition - centerLocal;
        return away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.up;
    }
}