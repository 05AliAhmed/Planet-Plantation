using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu]
public class ObjDatabaseSO : ScriptableObject
{
    public List<ObjectData> objsData;
}

[Serializable]

public class ObjectData
{
    [field: SerializeField] public string Name { get; private set; }
    [field: SerializeField] public int ID { get; private set; }
    [field: SerializeField] public Vector2Int Size { get; private set; } = Vector2Int.one;
    [field: SerializeField] public GameObject prefab { get; private set; }
    [field: SerializeField] public int Price { get; private set; }   // [NEW] shop price, 0 = not for sale
    [field: SerializeField] public int Income { get; private set; } // connecting income directly to Object data baseSO
}