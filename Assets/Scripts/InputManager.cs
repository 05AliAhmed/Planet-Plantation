//using System;
//using UnityEngine;
//using UnityEngine.EventSystems;
//using static Readme;

//public class InputManager : MonoBehaviour
//{
//    [SerializeField] private float moveSpeed = 3f;
//    [SerializeField] private float damping = 0.3f;
//    [SerializeField] private float padding = 5f;
//    [SerializeField] private Transform ground;
//    public LayerMask placementLayerMask;
//    public Camera scnCam;
//    public bool IsOverPlacementArea { get; private set; }   // true only if the last ray hit a placement collider
//    private Vector3 lastPos;
//    // private float moveX;
//    private Vector2 strtPos;
//    private Vector3 move;
//    private float tapThreshold = 10f;

//    private float minX; float maxX; float minZ; float maxZ;
//    public bool isPlacing;


//    public event Action OnClicked, OnExit;

//    private void Start()
//    {
//        isPlacing = false;
//        Renderer rend = ground.GetComponent<Renderer>();
//        Vector3 size = rend.bounds.size;
//        Vector3 center = rend.bounds.center;
//        minX = (center.x - size.x / 2) + padding;
//        maxX = (center.x + size.x / 2) - padding;
//        minZ = (center.z - size.z / 2) + padding;
//        maxZ = (center.z + size.z / 2) - padding;

//        // [NEW] if padding is bigger than half the ground, pin the camera to the centre
//        // instead of letting min > max (Mathf.Clamp would behave oddly)
//        if (minX > maxX) minX = maxX = center.x;
//        if (minZ > maxZ) minZ = maxZ = center.z;
//    }

//    private void Update()
//    {
//        if (Input.touchCount > 0)
//        {
//            Touch touch = Input.GetTouch(0);
//            if (touch.phase == TouchPhase.Began)
//            {
//                strtPos = touch.position;
//                move = Vector3.zero;        // [NEW] a new touch stops any leftover inertia
//            }
//            if (touch.phase == TouchPhase.Ended)
//            {
//                float distance = Vector2.Distance(strtPos, touch.position);
//                if (distance < tapThreshold)
//                {
//                    OnClicked?.Invoke(); // now on draging shouhld  be no obj  placements, working
//                }
//            }
//            // CAMERA MOVEMENT (DRAG)
//            if (touch.phase == TouchPhase.Moved && isPlacing == false)
//            {
//                Vector2 delta = touch.deltaPosition;
//                move = new Vector3(-delta.x, 0, -delta.y) * moveSpeed * Time.deltaTime;
//                MoveCameraClamped(move);    // [CHANGED] one clamped move, applied once
//            }
//        }
//        else if (move.magnitude > 0.001f) // inertia effect, [CHANGED] only when no finger is down
//        {
//            MoveCameraClamped(move);        // [CHANGED] clamped too, so inertia can't push past the edge
//            // Smoothly slow down movement
//            move = Vector3.Lerp(move, Vector3.zero, damping * Time.deltaTime);
//        }
//        if (Input.GetKeyDown(KeyCode.Escape)) // need to work on this on button tap or something to go back, now working used escape btn to call stop placement directly
//            OnExit?.Invoke();


//    }

//    // [NEW] every camera move goes through here, so the camera can never leave the bounds
//    private void MoveCameraClamped(Vector3 delta)
//    {
//        Vector3 p = scnCam.transform.position + delta;
//        p.x = Mathf.Clamp(p.x, minX, maxX);
//        p.z = Mathf.Clamp(p.z, minZ, maxZ);
//        scnCam.transform.position = p;
//    }

//    public bool IsPointerOverUI()
//    {
//        return EventSystem.current.IsPointerOverGameObject();
//    }

//    public Vector3 PosOnGrid()
//    {
//        IsOverPlacementArea = false;
//        if (Input.touchCount > 0)
//        {
//            Vector3 touchPosition = Input.GetTouch(0).position;
//            Ray ray = scnCam.ScreenPointToRay(touchPosition);
//            RaycastHit hit;
//            if (Physics.Raycast(ray, out hit, 100, placementLayerMask))
//            {
//                lastPos = hit.point;
//                IsOverPlacementArea = true;
//            }
//        }
//        return lastPos;
//    }
//}

using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class InputManager : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float damping = 0.3f;
    [SerializeField] private float padding = 5f;
    [SerializeField] private Transform ground;
    public LayerMask placementLayerMask;
    public Camera scnCam;
    private Vector3 lastPos;
    // private float moveX;
    private Vector2 strtPos;
    private Vector3 move;
    private float tapThreshold = 10f;

    // [CHANGED] ground edges WITHOUT padding; the padding is applied when clamping, because it scales with zoom
    private float groundMinX; float groundMaxX; float groundMinZ; float groundMaxZ;
    private float referenceSize = 1f;       // [NEW] camera zoom at level start, where "padding" was tuned
    private bool blockTouch;                // [NEW] true from the start of a pinch until every finger is lifted
    public bool isPlacing;

    public bool IsOverPlacementArea { get; private set; }   // true only if the last ray hit a placement collider

    public event Action OnClicked, OnExit;

    private void Start()
    {
        isPlacing = false;
        Renderer rend = ground.GetComponent<Renderer>();
        Vector3 size = rend.bounds.size;
        Vector3 center = rend.bounds.center;
        groundMinX = center.x - size.x / 2;
        groundMaxX = center.x + size.x / 2;
        groundMinZ = center.z - size.z / 2;
        groundMaxZ = center.z + size.z / 2;

        // [NEW] CameraZoom has already clamped the starting zoom (Awake runs before Start)
        if (scnCam.orthographic && scnCam.orthographicSize > 0f) referenceSize = scnCam.orthographicSize;
    }

    // [NEW] 1 at the starting zoom, bigger when zoomed out, smaller when zoomed in
    private float ZoomRatio
    {
        get { return scnCam.orthographic ? scnCam.orthographicSize / referenceSize : 1f; }
    }

    private void Update()
    {
        // a panel is open and we're not placing/removing: ignore touch so drags on UI can't move the camera
        if (GameState.PanelOpen && !isPlacing && !GameState.Placing)
        {
            move = Vector3.zero;                        // no leftover slide when the panel closes
            if (Input.GetKeyDown(KeyCode.Escape)) OnExit?.Invoke();
            return;
        }

        // [NEW] Two or more fingers = pinch zoom (CameraZoom handles it). Ignore taps and drags until
        // every finger is lifted, otherwise lifting one finger after a pinch would pan the camera
        // or place a tree.
        if (Input.touchCount >= 2) { blockTouch = true; move = Vector3.zero; }
        else if (Input.touchCount == 0) blockTouch = false;

        if (Input.touchCount > 0)
        {
            if (!blockTouch)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    strtPos = touch.position;
                    move = Vector3.zero;        // a new touch stops any leftover inertia
                }
                if (touch.phase == TouchPhase.Ended)
                {
                    float distance = Vector2.Distance(strtPos, touch.position);
                    if (distance < tapThreshold)
                    {
                        OnClicked?.Invoke(); // now on draging shouhld  be no obj  placements, working
                    }
                }
                // CAMERA MOVEMENT (DRAG)
                if (touch.phase == TouchPhase.Moved && isPlacing == false)
                {
                    Vector2 delta = touch.deltaPosition;
                    // [CHANGED] * ZoomRatio: the same finger movement covers more ground when zoomed out
                    move = new Vector3(-delta.x, 0, -delta.y) * moveSpeed * ZoomRatio * Time.deltaTime;
                    MoveCameraClamped(move);
                }
            }
        }
        else if (move.magnitude > 0.001f) // inertia effect, only when no finger is down
        {
            MoveCameraClamped(move);
            // Smoothly slow down movement
            move = Vector3.Lerp(move, Vector3.zero, damping * Time.deltaTime);
        }
        if (Input.GetKeyDown(KeyCode.Escape)) // need to work on this on button tap or something to go back, now working used escape btn to call stop placement directly
            OnExit?.Invoke();
    }

    // Every camera move goes through here, so the camera can never leave the bounds.
    // [CHANGED] the padding grows with zoom: zoomed out you see more, so you need more margin.
    private void MoveCameraClamped(Vector3 delta)
    {
        float pad = padding * ZoomRatio;
        float minX = groundMinX + pad;
        float maxX = groundMaxX - pad;
        float minZ = groundMinZ + pad;
        float maxZ = groundMaxZ - pad;

        // if the margin is bigger than the ground, pin the camera to the centre
        if (minX > maxX) minX = maxX = (groundMinX + groundMaxX) * 0.5f;
        if (minZ > maxZ) minZ = maxZ = (groundMinZ + groundMaxZ) * 0.5f;

        Vector3 p = scnCam.transform.position + delta;
        p.x = Mathf.Clamp(p.x, minX, maxX);
        p.z = Mathf.Clamp(p.z, minZ, maxZ);
        scnCam.transform.position = p;
    }

    // [NEW] CameraZoom calls this after changing the zoom
    public void ClampCamera()
    {
        MoveCameraClamped(Vector3.zero);
    }

    public bool IsPointerOverUI()
    {
        return EventSystem.current.IsPointerOverGameObject();
    }

    public Vector3 PosOnGrid()
    {
        IsOverPlacementArea = false;
        if (Input.touchCount > 0)
        {
            Vector3 touchPosition = Input.GetTouch(0).position;
            // touchPosition.z = scnCam.nearClipPlane;
            Ray ray = scnCam.ScreenPointToRay(touchPosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 100, placementLayerMask))
            {
                lastPos = hit.point;
                IsOverPlacementArea = true;
            }
        }
        return lastPos;
    }
}