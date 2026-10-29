using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.GridSystem
{
    // Everything at one (x, y, z) position: ground, water, or both.
    // Z *is* the elevation — no separate elevation field.
    // No Tilemap/visual logic here.
    public class GridCell
    {
        private readonly Vector3Int _position;
        private TerrainType _terrain;
        private bool _hasTerrain; // TerrainType is an enum and can't be null, so this flag says whether the cell has ground
        private WaterCell _water; // null means the cell has no water

        // Empty cell, for water to fill.
        public GridCell(Vector3Int position) { _position = position; }

        // Ground cell. Runs the constructor above first so the position is set.
        public GridCell(Vector3Int position, TerrainType terrain) : this(position)
        {
            SetTerrain(terrain);
        }

        public Vector3Int Position => _position;
        public TerrainType Terrain => _terrain; // Only meaningful when HasTerrain is true
        public bool HasTerrain => _hasTerrain;
        public WaterCell Water => _water;
        public bool HasWater => _water != null;

        // Nothing left in the cell, so GridManager can remove it.
        public bool IsEmpty => !_hasTerrain && _water == null;

        public void SetTerrain(TerrainType terrain)
        {
            _terrain = terrain;
            _hasTerrain = true;
        }

        public void ClearTerrain()
        {
            _hasTerrain = false;
        }

        public void SetWater(WaterCell water)
        {
            _water = water;
        }

        public void ClearWater()
        {
            _water = null;
        }
    }
}