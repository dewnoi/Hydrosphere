using UnityEngine;

/// <summary>
/// Stores data for a single grid cell, including its position,
/// terrain type, and water amount.
/// Independent of Tilemap and visual rendering.
/// </summary>
public class GridCell
{
    private Vector3Int position;
    private TerrainType terrain;
    private float waterAmount;

    /// <summary>
    /// Changes the terrain type of this cell.
    /// Used during testing and runtime biome generation.
    /// </summary>
    public void SetTerrain(TerrainType newTerrain)
    {
        terrain = newTerrain;
    }

    public GridCell(Vector3Int cellPosition, TerrainType cellTerrain)
    {
        position = cellPosition;
        terrain = cellTerrain;
        waterAmount = 0f;
    }

    public Vector3Int Position => position;
    public TerrainType Terrain => terrain;
    public float WaterAmount => waterAmount;

    /// <summary>
    /// Adds or removes water while preventing the amount from going below zero.
    /// </summary>
    public void AddWater(float amount)
    {
        waterAmount = Mathf.Max(0f, waterAmount + amount);
    }
}