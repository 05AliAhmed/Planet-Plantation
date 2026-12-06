using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put ONE of these in every gameplay level.
//  - When the level starts it puts the saved trees back (without using up inventory).
//  - When the game saves, SaveSystem asks it for a snapshot of the trees currently on the grid.
public class LevelSaveLoader : MonoBehaviour
{
    public static LevelSaveLoader Current { get; private set; }

    [SerializeField] private Grid grid;
    [SerializeField] private PlacementSys placementSys;
    [SerializeField] private ObjectPlacer objectPlacer;

    private void Awake()
    {
        Current = this;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Start()
    {
        Restore();
    }

    private void Restore()
    {
        List<SaveTree> saved = SaveSystem.GetTrees(SceneManager.GetActiveScene().name);
        if (saved.Count == 0) return;

        GridData treeGrid = placementSys.GetGridData();
        InventorySystem inventory = InventorySystem.Instance;
        if (inventory == null)
        {
            Debug.LogError("LevelSaveLoader: this level needs an InventorySystem to look up tree prefabs.", this);
            return;
        }

        foreach (SaveTree t in saved)
        {
            ObjectData data = inventory.GetData(t.id);
            if (data == null || data.prefab == null)
            {
                Debug.LogWarning("LevelSaveLoader: saved tree with unknown ID " + t.id + " was skipped.", this);
                continue;
            }

            Vector3Int cell = new Vector3Int(t.x, 0, t.z);
            if (!treeGrid.CanPlaceObjectAt(cell, data.Size)) continue;   // cell no longer free: skip it

            // same steps PlacementState uses when you place a tree
            int index = objectPlacer.PlaceObject(data.prefab, grid.CellToWorld(cell));
            treeGrid.AddObjectAt(cell, data.Size, data.ID, index);
        }
    }

    // The trees currently on the grid, for saving.
    public List<SaveTree> Snapshot()
    {
        var list = new List<SaveTree>();
        foreach (var placed in placementSys.GetGridData().GetAllPlaced())
            list.Add(new SaveTree { id = placed.id, x = placed.origin.x, z = placed.origin.z });
        return list;
    }
}