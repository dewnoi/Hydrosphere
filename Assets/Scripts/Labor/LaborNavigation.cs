using Hydrosphere.GridSystem;
using Hydrosphere.Structures;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hydrosphere.Labor
{
    public class LaborNavigation
    {
        public const int k_MaxStepHeight = 1;

        public static readonly Vector2Int[] PlaneDirection =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };

        private readonly GridManager _grid;

        public LaborNavigation(GridManager grid)
        {
            _grid = grid;
        }

        public bool HasGrid => _grid != null;

        // allowWater: count flooded cells as walkable, only while escaping water
        public bool IsWalkable(Vector2Int cell, bool allowWater = false)
        {
            if (_grid == null) return true;
            if (!_grid.IsInsideMap(cell)) return false;

            ColumnHeights heights = _grid.GetColumnHeights(cell);

            if (heights.Ground < GroundElevation) return false;
            if (heights.IsFlooded && !allowWater) return false;

            var surface = new Vector3Int(cell.x, cell.y, heights.Ground);

            if (!_grid.IsCellOccupied(surface)) return true;

            return _grid.TryGetPlacedObject(surface, out GameObject placed)
                && placed != null
                && placed.GetComponent<IGatherable>() != null;
        }

        // allowWater only for escaping water
        public bool CanStep(Vector2Int from, Vector2Int to, bool allowWater = false)
        {
            if (!IsWalkable(to, allowWater)) return false;

            return IsWithinStepHeight(from, to);
        }

        public bool IsWithinStepHeight(Vector2Int a, Vector2Int b)
        {
            if (_grid == null) return true;

            int climb = _grid.GetGroundHeight(b) - _grid.GetGroundHeight(a);
            return Mathf.Abs(climb) <= k_MaxStepHeight;
        }

        // NOTE : Temporal Remove later
        public bool IsOnMap(Vector2 position)
        {
            if (_grid == null) return true;

            return _grid.TryGetStandingCell(position, out Vector2Int cell) && IsWalkable(cell);
        }

        // The column a labor at position stands on
        public bool TryPlaceOnGround(Vector2 position, out Vector2Int cell)
        {
            cell = default;
            if (_grid == null) return false;

            if (!_grid.TryGetStandingCell(position, out cell))
                cell = _grid.WorldToCell(position);
            return true;
        }

        public ColumnHeights GetColumnHeights(Vector2Int cell) => _grid.GetColumnHeights(cell);

        // For rendering
        public Vector3 GetStandPosition(Vector2Int cell)
        {
            int groundHeight = Mathf.Max(TileManager.Instance.MinElevation, _grid.GetGroundHeight(cell));
            return _grid.CellToWorld(new Vector3Int(cell.x, cell.y, groundHeight)) + SortingLayers.LaborOffset;
        }

        // For moving
        public Vector2 GetStandPoint(Vector2Int cell) => GetStandPosition(cell);

        // Mid-step rendering
        public Vector2Int FrontMost(Vector2Int a, Vector2Int b)
        {
            Vector3 axis = GraphicsSettings.transparencySortAxis;
            return Vector3.Dot(GetStandPosition(b), axis) < Vector3.Dot(GetStandPosition(a), axis) ? b : a;
        }

        // Shift offset from Actual anchor and where it should stand
        public Vector2 SpriteOffset
        {
            get
            {
                if (_grid == null) return Vector2.zero;

                Vector2 center = _grid.CellToWorldAtHeight(Vector2Int.zero, 0);
                Vector2 corner = _grid.UnityGrid.CellToWorld(Vector3Int.zero);
                return center - corner;
            }
        }

        private static int GroundElevation => TileManager.Instance != null ? TileManager.Instance.GroundElevation : 0;
    }
}