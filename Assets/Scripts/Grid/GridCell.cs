using UnityEngine;

/// <summary>
/// Stores data for a single grid cell, including its position,
/// terrain type, and water amount.
/// Independent of Tilemap and visual rendering.
/// </summary>
public class GridCell
{
    private const int MIN_ELEVATION = 0;
    private const int MAX_ELEVATION = 10;
    private Vector3Int position;
    private TerrainType terrain;
    private int elevationLevel;
    private float waterAmount;

    /// <summary>
    /// Changes the terrain type of this cell.
    /// Used during testing and runtime biome generation.
    /// </summary>
    public void SetTerrain(TerrainType newTerrain)
    {
        terrain = newTerrain;
    }

    public GridCell(Vector3Int cellPosition, TerrainType cellTerrain, int elevation)
    {
        position = cellPosition;
        terrain = cellTerrain;
        elevationLevel = Mathf.Clamp(elevation, MIN_ELEVATION, MAX_ELEVATION);
        waterAmount = 0f;
    }

    public Vector3Int Position => position;
    public TerrainType Terrain => terrain;
    public int ElevationLevel => elevationLevel;
    public float WaterAmount => waterAmount;

    /// <summary>
    /// Adds or removes water while preventing the amount from going below zero.
    /// </summary>
    public void AddWater(float amount)
    {
        waterAmount = Mathf.Max(0f, waterAmount + amount);
    }

    /// <summary>
    /// Sets the elevation level of the cell while keeping it within the allowed range.
    /// </summary>
    public void SetElevation(int newElevation)
    {
        elevationLevel = Mathf.Clamp(newElevation, MIN_ELEVATION, MAX_ELEVATION);
    }
}