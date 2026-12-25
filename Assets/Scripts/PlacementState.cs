using UnityEngine;

public class PlacementState : IBuildingState
{
    private int selectedObjectIndex = -1;
    int ID;
    Grid grid;
    PreviewSys previewSys;
    ObjDatabaseSO dataBase;
    GridData plantData;
    ObjectPlacer objectPlacer;
    InventorySystem inventory;

    public PlacementState(int iD, // how does this work??
                          Grid grid,
                          PreviewSys previewSys,
                          ObjDatabaseSO dataBase,
                          GridData plantdata,
                          ObjectPlacer objectPlacer,
                          InventorySystem inventory)
    {
        ID = iD;
        this.grid = grid;
        this.previewSys = previewSys;
        this.dataBase = dataBase;
        this.plantData = plantdata;
        this.objectPlacer = objectPlacer;
        this.inventory = inventory;

        selectedObjectIndex = dataBase.objsData.FindIndex(objInd => objInd.ID == ID);
        if (selectedObjectIndex > -1)
        {
            previewSys.StartShowingPlacementPreview(dataBase.objsData[selectedObjectIndex].prefab,
                                            dataBase.objsData[selectedObjectIndex].Size);
        }
        else throw new System.Exception($"No Object With ID {iD}");
        this.inventory = inventory;
    }

    public void EndState()
    {
        previewSys.StopShowingPreview();
    }

    public void OnAction(Vector3Int cellPos)
    {
        bool placementValidity = CheckPlacementValidity(cellPos, selectedObjectIndex);
        if (placementValidity == false)
            return;

        if (!inventory.RemoveItem(ID)) return;   // none left, so don't place

        int index = objectPlacer.PlaceObject(dataBase.objsData[selectedObjectIndex].prefab, grid.CellToWorld(cellPos));

        GridData selectedData = plantData;
        selectedData.AddObjectAt(cellPos,
            dataBase.objsData[selectedObjectIndex].Size,
            dataBase.objsData[selectedObjectIndex].ID,
            index);
        previewSys.UpdatePosition(grid.CellToWorld(cellPos), false);
        AudioManager.Play(Sfx.TreePlace);
    }

    private bool CheckPlacementValidity(Vector3Int cellPos, int selectedObjectIndex)
    {
        GridData selectedData = plantData;
        return selectedData.CanPlaceObjectAt(cellPos, dataBase.objsData[selectedObjectIndex].Size)
           && inventory.HasItem(ID);
    }

    public void UpdateState(Vector3Int cellPos)
    {
        bool placementValidity = CheckPlacementValidity(cellPos, selectedObjectIndex);
        previewSys.UpdatePosition(grid.CellToWorld(cellPos), placementValidity);
    }
}
