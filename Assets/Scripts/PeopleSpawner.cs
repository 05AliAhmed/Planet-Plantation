//using UnityEngine;

//// Spawns people on random free cells of the ground.
//// A cell is "free" if it has no tree (tree GridData) and no person (people GridData).
//public class PeopleSpawner : MonoBehaviour
//{
//    [SerializeField] private GameObject personPrefab;   // must have a PeopleAI component
//    [SerializeField] private Transform peopleParent;    // optional, keeps the hierarchy tidy
//    [SerializeField] private bool spawnOnStart = true;

//    private void Start()
//    {
//        if (spawnOnStart) SpawnAll();
//    }

//    public void SpawnAll()
//    {
//        int count = PeopleWorld.Instance.Settings.spawnCount;
//        for (int i = 0; i < count; i++) SpawnOne();
//    }

//    public bool SpawnOne()
//    {
//        PeopleWorld world = PeopleWorld.Instance;
//        int attempts = world.Settings.spawnAttempts;

//        for (int a = 0; a < attempts; a++)
//        {
//            Vector3Int cell = world.RandomCellInBounds();
//            if (world.TreeGrid.IsOccupied(cell)) continue;      // tree here, pick a new cell

//            int id = world.NextPersonId();
//            if (!world.PeopleGrid.TryOccupy(cell, id)) continue; // person here, pick a new cell

//            GameObject go = Instantiate(personPrefab, world.CellCenter(cell), Quaternion.identity, peopleParent);
//            PeopleAI ai = go.GetComponent<PeopleAI>();
//            if (ai == null)
//            {
//                Debug.LogError("PeopleSpawner: person prefab has no PeopleAI component.", this);
//                world.PeopleGrid.Vacate(cell, id);
//                Destroy(go);
//                return false;
//            }
//            ai.Initialize(id, cell);
//            return true;
//        }

//        Debug.LogWarning("PeopleSpawner: couldn't find a free cell to spawn a person.", this);
//        return false;
//    }
//}


using System.Collections.Generic;
using UnityEngine;

// Spawns people on random free cells of the walk area.
// A cell is "free" if it has no tree (tree GridData) and no person (people GridData).
// Each person is a random pick from the Person Prefabs list.
public class PeopleSpawner : MonoBehaviour
{
    [Tooltip("Person prefabs. One is picked at random for each person. Every prefab needs a PeopleAI component.")]
    [SerializeField] private List<GameObject> personPrefabs = new List<GameObject>();
    [SerializeField] private Transform peopleParent;    // optional, keeps the hierarchy tidy
    [SerializeField] private bool spawnOnStart = true;

    private List<GameObject> validPrefabs;              // the list without empty slots or prefabs missing PeopleAI

    private void Start()
    {
        if (spawnOnStart) SpawnAll();
    }

    public void SpawnAll()
    {
        if (!PrepareList()) return;

        int count = PeopleWorld.Instance.Settings.spawnCount;
        for (int i = 0; i < count; i++) SpawnOne();
    }

    public bool SpawnOne()
    {
        if (!PrepareList()) return false;

        PeopleWorld world = PeopleWorld.Instance;
        int attempts = world.Settings.spawnAttempts;

        for (int a = 0; a < attempts; a++)
        {
            Vector3Int cell = world.RandomCellInBounds();
            if (world.TreeGrid.IsOccupied(cell)) continue;      // tree here, pick a new cell

            int id = world.NextPersonId();
            if (!world.PeopleGrid.TryOccupy(cell, id)) continue; // person here, pick a new cell

            GameObject prefab = validPrefabs[Random.Range(0, validPrefabs.Count)];
            GameObject go = Instantiate(prefab, world.CellCenter(cell), Quaternion.identity, peopleParent);
            PeopleAI ai = go.GetComponent<PeopleAI>();
            if (ai == null)                                     // can't happen after PrepareList, kept as a safety net
            {
                world.PeopleGrid.Vacate(cell, id);
                Destroy(go);
                return false;
            }
            ai.Initialize(id, cell);
            return true;
        }

        Debug.LogWarning("PeopleSpawner: couldn't find a free cell to spawn a person.", this);
        return false;
    }

    // Builds the usable list once: skips empty slots and prefabs that have no PeopleAI.
    private bool PrepareList()
    {
        if (validPrefabs != null) return validPrefabs.Count > 0;

        validPrefabs = new List<GameObject>();
        foreach (GameObject p in personPrefabs)
        {
            if (p == null) continue;
            if (p.GetComponent<PeopleAI>() == null)
            {
                Debug.LogError("PeopleSpawner: '" + p.name + "' has no PeopleAI component, so it was skipped.", this);
                continue;
            }
            validPrefabs.Add(p);
        }

        if (validPrefabs.Count == 0)
            Debug.LogError("PeopleSpawner: add at least one person prefab (with a PeopleAI component) to Person Prefabs.", this);

        return validPrefabs.Count > 0;
    }
}