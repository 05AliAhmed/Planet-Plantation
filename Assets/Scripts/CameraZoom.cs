using UnityEngine;
using UnityEngine.EventSystems;

// Zoom for an ORTHOGRAPHIC gameplay camera. Zooming is toward the centre of the screen.
//   Editor:  mouse wheel, or the + / - keys (in case the Device Simulator swallows the wheel)
//   Phone:   two-finger pinch
// Zoom is blocked while a UI panel is open. Put this on the gameplay camera.
public class CameraZoom : MonoBehaviour
{
    [SerializeField] private Camera cam;                    // leave empty to use the Camera on this object
    [SerializeField] private InputManager inputManager;     // so the camera stays inside the bounds after zooming

    [Header("Zoom limits (orthographic size: bigger = more zoomed out)")]
    [SerializeField] private float minSize = 10f;           // most zoomed in
    [SerializeField] private float maxSize = 29f;           // most zoomed out

    [Header("Speed")]
    [SerializeField] private float scrollSpeed = 2f;        // size per mouse-wheel notch
    [SerializeField] private float keyZoomSpeed = 15f;      // size per second for the + / - keys
    [SerializeField] private float pinchSpeed = 25f;        // size per screen-height of finger movement
    [SerializeField] private float smoothTime = 0.1f;       // 0 = instant

    private float targetSize;
    private float velocity;
    private bool pinching;
    private bool pinchBlocked;
    private float lastPinchDistance;

    private void Awake()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;

        if (!cam.orthographic)
            Debug.LogWarning("CameraZoom: set the camera's Projection to Orthographic, otherwise zoom does nothing.", this);

        if (maxSize < minSize) maxSize = minSize;
        targetSize = Mathf.Clamp(cam.orthographicSize, minSize, maxSize);
        cam.orthographicSize = targetSize;
    }

    private void Update()
    {
        if (!cam.orthographic) return;

        if (GameState.PanelOpen || GameState.TutorialBlocking)
        {
            pinching = false;       // no zooming while a panel is open
        }
        else
        {
            HandleScrollAndKeys();
            HandlePinch();
        }

        ApplyZoom();
    }

    private void HandleScrollAndKeys()
    {
        // mouse wheel: scroll up = zoom in
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f && !IsMouseOverUI())
            targetSize = Mathf.Clamp(targetSize - scroll * scrollSpeed, minSize, maxSize);

        // + / - keys
        float key = 0f;
        if (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus)) key += 1f;    // zoom in
        if (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus)) key -= 1f;    // zoom out
        if (key != 0f)
            targetSize = Mathf.Clamp(targetSize - key * keyZoomSpeed * Time.unscaledDeltaTime, minSize, maxSize);
    }

    private void HandlePinch()
    {
        if (Input.touchCount != 2)
        {
            pinching = false;
            pinchBlocked = false;
            return;
        }

        Touch a = Input.GetTouch(0);
        Touch b = Input.GetTouch(1);

        if (!pinching)
        {
            pinching = true;
            lastPinchDistance = Vector2.Distance(a.position, b.position);
            pinchBlocked = IsTouchOverUI(a) || IsTouchOverUI(b);    // a pinch that starts on UI is ignored
            return;
        }
        if (pinchBlocked) return;

        float distance = Vector2.Distance(a.position, b.position);
        float change = (distance - lastPinchDistance) / Screen.height;   // same feel on every screen size
        lastPinchDistance = distance;

        // fingers spreading apart (change > 0) = zoom in
        targetSize = Mathf.Clamp(targetSize - change * pinchSpeed, minSize, maxSize);
    }

    private void ApplyZoom()
    {
        float before = cam.orthographicSize;

        if (smoothTime <= 0f)
            cam.orthographicSize = targetSize;
        else
            cam.orthographicSize = Mathf.SmoothDamp(before, targetSize, ref velocity, smoothTime,
                                                    Mathf.Infinity, Time.unscaledDeltaTime);

        // the allowed camera area depends on the zoom, so re-check the position
        if (!Mathf.Approximately(before, cam.orthographicSize) && inputManager != null)
            inputManager.ClampCamera();
    }

    private static bool IsMouseOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private static bool IsTouchOverUI(Touch t)
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
    }
}