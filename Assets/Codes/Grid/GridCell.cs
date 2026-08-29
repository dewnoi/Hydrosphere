using UnityEngine;
using UnityEngine.UIElements;

public class GridCell
{
    private Vector3Int position;
    private TerrainType terrain;
    private float waterAmount;

    public GridCell(Vector3Int cellPosition, TerrainType cellTerrain){
        position = cellPosition;
        terrain = cellTerrain;
        waterAmount = 0f;
    }

    public Vector3Int Position => position;
    public TerrainType Terrain => terrain;
    public float WaterAmount => waterAmount;

    public void AddWater(float amount){
        waterAmount = Mathf.Max(0f, waterAmount + amount);
    }
}
