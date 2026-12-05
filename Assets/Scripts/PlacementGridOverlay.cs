using UnityEngine;

// Draws the grid lines ONLY over placement patches.
// Every time this object is switched on (PlacementSys does that in StartPlacement), it finds all
// colliders on the placement layer(s) and builds one grid quad per collider, snapped to whole grid
// cells. Add a new patch to the level and it just works, nothing to maintain.
//
// Put this on an empty object and assign that object as "Grid Visualization" in PlacementSys.
public class PlacementGridOverlay : MonoBehaviour
{
    [SerializeField] private Grid grid;                 // the object that has the Grid component
    [SerializeField] private InputManager inputManager; // its Placement Layer Mask decides which colliders count
    [SerializeField] private Material gridMaterial;     // your Grid Shader material
    [SerializeField] private float heightOffset = 0.02f; // lift above the patch so the surfaces don't flicker

    private const float Edge = 0.001f;                  // keeps exact-edge patches from grabbing an extra cell

    private void OnEnable()
    {
        Rebuild();
    }

    public void Rebuild()
    {
        if (grid == null || inputManager == null || gridMaterial == null)
        {
            Debug.LogError("PlacementGridOverlay: assign Grid, Input Manager and Grid Material.", this);
            return;
        }

        // remove the previous overlays
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        // one overlay per collider on the placement layer(s)
        int mask = inputManager.placementLayerMask.value;
        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
        foreach (Collider col in colliders)
        {
            if ((mask & (1 << col.gameObject.layer)) == 0) continue;
            CreateOverlay(col.bounds);
        }
    }

    private void CreateOverlay(Bounds b)
    {
        // which whole cells does this patch touch?
        Vector3Int minCell = grid.WorldToCell(new Vector3(b.min.x + Edge, b.center.y, b.min.z + Edge));
        Vector3Int maxCell = grid.WorldToCell(new Vector3(b.max.x - Edge, b.center.y, b.max.z - Edge));

        // world rectangle that covers exactly those cells
        Vector3 min = grid.CellToWorld(new Vector3Int(minCell.x, 0, minCell.z));
        Vector3 max = grid.CellToWorld(new Vector3Int(maxCell.x + 1, 0, maxCell.z + 1));

        float width = max.x - min.x;
        float depth = max.z - min.z;
        if (width <= 0f || depth <= 0f) return;

        // A Unity Plane is 10 x 10 units, so scale = size / 10. Your shader reads the object's scale
        // (x 10 "Defaultscale"), which gives one grid cell per unit when the material's Size is 1.
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Plane);
        quad.name = "GridOverlay";
        Destroy(quad.GetComponent<Collider>());         // overlays must never be hit by placement raycasts

        quad.transform.SetParent(transform, false);
        quad.transform.rotation = Quaternion.identity;
        quad.transform.position = new Vector3((min.x + max.x) * 0.5f, b.max.y + heightOffset, (min.z + max.z) * 0.5f);

        Vector3 parentScale = transform.lossyScale;     // keeps the result right even if the parent is scaled
        quad.transform.localScale = new Vector3(width / 10f / parentScale.x, 1f, depth / 10f / parentScale.z);

        Renderer r = quad.GetComponent<Renderer>();
        r.sharedMaterial = gridMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }
}