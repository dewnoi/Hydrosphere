using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.GridSystem
{
    /// <summary>
    /// Data for one solid block at a specific (x, y, z) position.
    /// Z *is* the elevation — no separate elevation field.
    /// No Tilemap/visual logic here.
    /// </summary>
    public class GridCell
    {
        private Vector3Int _position;
        private TerrainType _terrain;

        public GridCell(Vector3Int cellPosition, TerrainType cellTerrain)
        {
            _position = cellPosition;
            _terrain = cellTerrain;
        }

        public Vector3Int Position => _position;
        public TerrainType Terrain => _terrain;

        public void SetTerrain(TerrainType newTerrain) => _terrain = newTerrain;
    }
}
