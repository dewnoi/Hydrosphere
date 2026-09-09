using UnityEngine;

/// <summary>
/// Data for one grid cell: position, terrain, elevation, water.
/// No Tilemap/visual logic here.
/// </summary>
public class GridCell
{
    public const int SURFACE_ELEVATION = 5;
    public const int MIN_ELEVATION = 0;
    public const int MAX_ELEVATION = 10;

    private Vector3Int _position;
    private TerrainType _terrain;
    private int _elevationLevel;
    private float _waterAmount;

    public GridCell(Vector3Int cellPosition, TerrainType cellTerrain, int elevation)
    {
        _position = cellPosition;
        _terrain = cellTerrain;
        _elevationLevel = Mathf.Clamp(elevation, MIN_ELEVATION, MAX_ELEVATION);
        _waterAmount = 0f;
    }

    public Vector3Int Position => _position;
    public TerrainType Terrain => _terrain;
    public int ElevationLevel => _elevationLevel;
    public float WaterAmount => _waterAmount;

    /// <summary>Used during testing/biome generation.</summary>
    public void SetTerrain(TerrainType newTerrain) => _terrain = newTerrain;

    /// <summary>Adds/removes water, never goes below zero.</summary>
    public void AddWater(float amount) => _waterAmount = Mathf.Max(0f, _waterAmount + amount);

    /// <summary>Sets elevation, clamped to allowed range.</summary>
    public void SetElevation(int level) => _elevationLevel = Mathf.Clamp(level, MIN_ELEVATION, MAX_ELEVATION);

    /// <summary>Lowers elevation by 1. Returns false if already at minimum.</summary>
    public bool Excavate()
    {
        if (_elevationLevel <= MIN_ELEVATION) return false;
        SetElevation(_elevationLevel - 1);
        return true;
    }
}