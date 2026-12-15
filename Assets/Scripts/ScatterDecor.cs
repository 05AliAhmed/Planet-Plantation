using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Scatters decorative prefabs (trees, flowers, rocks...) over the ground plane and keeps them off the
// placement patches. Each "layer" has its own prefabs and density.
//
// Use it:  Inspector > this component's ⋮ menu > "Scatter Now"   (and "Clear Scatter")
// The result is saved in the scene, so you can look at it, tweak it, and re-roll it.
// Put this component on an empty object at position 0,0,0 with scale 1.
//
// The scattered objects are DECORATION ONLY: they aren't on the placement grid, people and trees ignore
// them, and they should not have a TreeBehaviour on them.
public class ScatterDecor : MonoBehaviour
{
    [Serializable]
    public class ScatterLayer
    {
        public string name = "Layer";
        [Tooltip("Prefab variants. One is picked at random for each object.")]
        public GameObject[] prefabs;
        [Tooltip("Attempts per 100 square units of ground. Keep-clear areas and spacing remove some, so the final count is lower.")]
        public float density = 5f;
        [Tooltip("Hard limit for this layer.")]
        public int maxObjects = 2000;
        [Tooltip("Minimum distance between two objects of THIS layer (centre to centre). 0 = they may overlap.")]
        public float minSpacing = 2f;
        [Tooltip("Size of one object's footprint. Used to keep different layers from overlapping each other.")]
        public float footprintRadius = 0.5f;
        [Tooltip("Keep this layer away from objects of the layers above it in the list (e.g. flowers away from trees).")]
        public bool avoidOtherLayers = true;
        [Tooltip("Random size multiplier between these two values.")]
        public Vector2 scaleRange = new Vector2(0.8f, 1.2f);
        public bool randomYRotation = true;
        [Tooltip("Lift (or sink) the object relative to the ground.")]
        public float yOffset = 0f;
    }

    [Header("Where")]
    [Tooltip("The Mesh Renderer of the ground plane.")]
    [SerializeField] private Renderer ground;
    [Tooltip("Stay this far from the edge of the ground.")]
    [SerializeField] private float edgeMargin = 1f;
    [Tooltip("Optional parent for the scattered objects. Empty = this object.")]
    [SerializeField] private Transform container;

    [Header("Keep clear")]
    [Tooltip("Colliders on these layers are the placement patches (the Placement layer).")]
    [SerializeField] private LayerMask patchLayers;
    [SerializeField] private float patchMargin = 1f;
    [Tooltip("Optional: anything with a collider on these layers (houses, roads...) is kept clear too.")]
    [SerializeField] private LayerMask otherBlockers;
    [SerializeField] private float blockerRadius = 1f;

    [Header("What to scatter (later layers avoid earlier ones)")]
    [SerializeField]
    private List<ScatterLayer> layers = new List<ScatterLayer>
    {
        new ScatterLayer { name = "Trees",   density = 3f,  minSpacing = 3f,   footprintRadius = 0.8f, scaleRange = new Vector2(0.8f, 1.3f) },
        new ScatterLayer { name = "Flowers", density = 30f, minSpacing = 0.8f, footprintRadius = 0.2f, scaleRange = new Vector2(0.8f, 1.2f) },
    };

    [Header("Randomness")]
    [Tooltip("On: the same layout every time you press Scatter. Off: a new layout each time.")]
    [SerializeField] private bool useFixedSeed = true;
    [SerializeField] private int seed = 12345;

    [Header("Playing")]
    [Tooltip("Off (recommended): use the layout saved in the scene. On: scatter again when the game starts.")]
    [SerializeField] private bool scatterOnPlay = false;

    private const string RootName = "ScatterRoot";

    private struct Placed
    {
        public Vector2 pos;
        public float radius;
        public int layer;
    }

    private void Start()
    {
        if (scatterOnPlay) Scatter();
    }

    // ---------- scatter ----------

    [ContextMenu("Scatter Now")]
    public void Scatter()
    {
        if (ground == null)
        {
            Debug.LogError("ScatterDecor: assign the Ground (the plane's Renderer).", this);
            return;
        }

        Clear();

        System.Random rng = useFixedSeed ? new System.Random(seed) : new System.Random();

        Bounds gb = ground.bounds;
        float minX = gb.min.x + edgeMargin, maxX = gb.max.x - edgeMargin;
        float minZ = gb.min.z + edgeMargin, maxZ = gb.max.z - edgeMargin;
        if (maxX <= minX || maxZ <= minZ)
        {
            Debug.LogError("ScatterDecor: Edge Margin is bigger than the ground.", this);
            return;
        }
        float area = (maxX - minX) * (maxZ - minZ);
        float groundY = gb.max.y;

        List<Rect> patchRects = CollectPatchRects();

        // spatial hash so spacing checks stay fast even with thousands of objects
        float cellSize = 0.5f;
        foreach (ScatterLayer l in layers)
            cellSize = Mathf.Max(cellSize, l.minSpacing, l.footprintRadius * 2f);
        Dictionary<Vector2Int, List<Placed>> grid = new Dictionary<Vector2Int, List<Placed>>();

        Transform root = NewChild(RootName, container != null ? container : transform);
        HashSet<GameObject> warned = new HashSet<GameObject>();
        int total = 0;

        for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
        {
            ScatterLayer layer = layers[layerIndex];
            if (layer.prefabs == null || layer.prefabs.Length == 0 || layer.density <= 0f) continue;

            Transform layerRoot = NewChild(string.IsNullOrEmpty(layer.name) ? "Layer" + layerIndex : layer.name, root);
            int tries = Mathf.Min(200000, Mathf.RoundToInt(layer.density * area / 100f));
            int placed = 0;

            for (int i = 0; i < tries && placed < layer.maxObjects; i++)
            {
                float x = Mathf.Lerp(minX, maxX, (float)rng.NextDouble());
                float z = Mathf.Lerp(minZ, maxZ, (float)rng.NextDouble());
                Vector2 p = new Vector2(x, z);

                if (InAnyRect(patchRects, p)) continue;                                  // on a placement patch
                Vector3 pos = new Vector3(x, groundY, z);
                if (otherBlockers.value != 0 &&
                    Physics.CheckSphere(pos, blockerRadius, otherBlockers, QueryTriggerInteraction.Ignore)) continue;   // house, road...
                if (TooClose(grid, cellSize, p, layer, layerIndex)) continue;            // too crowded

                GameObject prefab = layer.prefabs[rng.Next(layer.prefabs.Length)];
                if (prefab == null) continue;

                if (prefab.GetComponentInChildren<TreeBehaviour>() != null && warned.Add(prefab))
                    Debug.LogWarning("ScatterDecor: '" + prefab.name + "' has a TreeBehaviour, so scattered copies will earn money and be hit by events. Use a decoration-only prefab.", this);

                Spawn(prefab, layerRoot, pos, layer, rng);

                Vector2Int cell = CellOf(p, cellSize);
                List<Placed> list;
                if (!grid.TryGetValue(cell, out list))
                {
                    list = new List<Placed>();
                    grid[cell] = list;
                }
                list.Add(new Placed { pos = p, radius = layer.footprintRadius, layer = layerIndex });

                placed++;
                total++;
            }

            Debug.Log("ScatterDecor: '" + layerRoot.name + "' placed " + placed + " (tried " + tries + ").", this);
        }

        MarkDirty();
        Debug.Log("ScatterDecor: placed " + total + " objects in total.", this);
    }

    [ContextMenu("Clear Scatter")]
    public void Clear()
    {
        Transform parent = container != null ? container : transform;
        Transform old = parent.Find(RootName);
        if (old == null) return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Undo.DestroyObjectImmediate(old.gameObject);
            MarkDirty();
            return;
        }
#endif
        old.name = RootName + " (removing)";    // Destroy is delayed a frame; the new root must not clash with it
        Destroy(old.gameObject);
    }

    // ---------- helpers ----------

    // Rectangles (on the ground) covered by the placement patches, widened by the margin.
    private List<Rect> CollectPatchRects()
    {
        List<Rect> rects = new List<Rect>();
        if (patchLayers.value == 0) return rects;

        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
        foreach (Collider c in colliders)
        {
            if (!c.enabled) continue;
            if ((patchLayers.value & (1 << c.gameObject.layer)) == 0) continue;
            Bounds b = c.bounds;
            rects.Add(Rect.MinMaxRect(b.min.x - patchMargin, b.min.z - patchMargin,
                                      b.max.x + patchMargin, b.max.z + patchMargin));
        }
        return rects;
    }

    private static bool InAnyRect(List<Rect> rects, Vector2 p)
    {
        for (int i = 0; i < rects.Count; i++)
            if (rects[i].Contains(p)) return true;
        return false;
    }

    private static Vector2Int CellOf(Vector2 p, float cellSize)
    {
        return new Vector2Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.y / cellSize));
    }

    // Too close to something already placed?
    private static bool TooClose(Dictionary<Vector2Int, List<Placed>> grid, float cellSize, Vector2 p,
                                 ScatterLayer layer, int layerIndex)
    {
        Vector2Int c = CellOf(p, cellSize);
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                List<Placed> list;
                if (!grid.TryGetValue(new Vector2Int(c.x + dx, c.y + dz), out list)) continue;

                foreach (Placed other in list)
                {
                    float sqr = (other.pos - p).sqrMagnitude;
                    if (other.layer == layerIndex)
                    {
                        if (sqr < layer.minSpacing * layer.minSpacing) return true;
                    }
                    else if (layer.avoidOtherLayers)
                    {
                        float need = layer.footprintRadius + other.radius;
                        if (sqr < need * need) return true;
                    }
                }
            }
        }
        return false;
    }

    private void Spawn(GameObject prefab, Transform parent, Vector3 pos, ScatterLayer layer, System.Random rng)
    {
        GameObject go;
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            // keep the link to the prefab when it really is a prefab asset
            if (PrefabUtility.GetPrefabAssetType(prefab) != PrefabAssetType.NotAPrefab)
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            else
                go = Instantiate(prefab, parent);
            Undo.RegisterCreatedObjectUndo(go, "Scatter decor");
        }
        else
        {
            go = Instantiate(prefab, parent);
        }
#else
        go = Instantiate(prefab, parent);
#endif

        float scale = Mathf.Lerp(layer.scaleRange.x, layer.scaleRange.y, (float)rng.NextDouble());
        Vector3 euler = prefab.transform.eulerAngles;
        float yaw = layer.randomYRotation ? (float)rng.NextDouble() * 360f : euler.y;

        go.transform.position = pos + Vector3.up * layer.yOffset;
        go.transform.rotation = Quaternion.Euler(euler.x, yaw, euler.z);
        go.transform.localScale = prefab.transform.localScale * scale;
    }

    private Transform NewChild(string childName, Transform parent)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(parent, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(go, "Scatter decor");
#endif
        return go.transform;
    }

    private void MarkDirty()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
}