using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Infiltration;
using Hydrosphere.Water;

namespace Hydrosphere.Controller
{
    // Infiltration debug for InspectMode.
    public class InfiltrationInspectDebug
    {
        // Every column inside the map.
        private readonly List<Vector3Int> _columns = new List<Vector3Int>();
        private bool _armed;

        public void Toggle()
        {
            TilePickerController picker = TilePickerController.Instance;
            if (picker == null) return;

            if (picker.IsPicking)
            {
                picker.CancelPick();
                _armed = false;
                Debug.Log("[InfiltrationDebug] OFF");
                return;
            }

            if (Arm()) Debug.Log("[InfiltrationDebug] ON");
        }

        // Called when inspect mode closes
        public void Stop()
        {
            if (!_armed) return;
            _armed = false;

            TilePickerController picker = TilePickerController.Instance;
            if (picker != null && picker.IsPicking) picker.CancelPick();
        }

        private bool Arm()
        {
            TilePickerController picker = TilePickerController.Instance;
            if (picker == null) return false;

            if (_columns.Count == 0) CollectColumns();

            picker.BeginPick(_columns, OnColumnClicked);
            _armed = picker.IsPicking;
            return _armed;
        }

        private void OnColumnClicked(Vector3Int cell)
        {
            Debug.Log(Describe(new Vector2Int(cell.x, cell.y)));
            Arm();
        }

        private void CollectColumns()
        {
            GridManager grid = GridManager.Instance;
            if (grid == null || grid.TileManager == null) return;

            BoundsInt bounds = grid.TileManager.GridTilemapBounds();
            for (int x = bounds.xMin; x < bounds.xMax; x++)
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                    if (grid.IsInsideMap(new Vector2Int(x, y)))
                        _columns.Add(new Vector3Int(x, y, 0));
        }

        private static string Describe(Vector2Int column)
        {
            InfiltrationManager infiltration = InfiltrationManager.Instance;
            GridManager grid = GridManager.Instance;
            WaterManager waterManager = WaterManager.Instance;
            if (infiltration == null || infiltration.Properties == null || grid == null || grid.TileManager == null || waterManager == null)
                return "[InfiltrationDebug] Not ready: InfiltrationManager (with TileProperties), GridManager or WaterManager is missing.";

            var tiles = grid.TileManager;
            ColumnHeights surface = GridManager.Instance.GetColumnHeights(column);

            var layers = new StringBuilder();
            float moistureTotal = 0f;
            float waterTotal = 0f;

            for (int z = tiles.MaxElevation; z >= tiles.MinElevation; z--)
            {
                var pos = new Vector3Int(column.x, column.y, z);
                bool hasBlock = grid.TryGetCell(pos, out GridCell cell);
                bool hasWater = waterManager.GetWaterAmount(pos, out float water) && water > 0f;
                if (!hasBlock && !hasWater) continue;

                layers.Append($"  z = {z,2}  ").Append(hasBlock ? $"[{cell.Terrain}]": "(no block)");

                if (hasWater)
                {
                    waterTotal += water;
                    layers.Append($" water = {water:F3}  ");
                }

                if (hasBlock)
                {
                    moistureTotal += cell.Moisture;
                    layers.Append($" moisture = {cell.Moisture:F3}  ");
                }

                layers.AppendLine();
            }

            string surfaceTerrain = grid.TryGetCell(new Vector3Int(column.x, column.y, surface.Top), out GridCell top) ? top.Terrain.ToString() : "none";

            return $"[InfiltrationDebug] ({column.x}, {column.y}) top z = {surface.Top} ({surfaceTerrain}) | moisture {moistureTotal:F3} | water {waterTotal:F3} | " +
                   $"last hour: tiles absorb {infiltration.LastAbsorbed:F3}, tiles to tiles down {infiltration.LastMovedDown:F3}, tiles to tiles sideway {infiltration.LastMovedSideways:F3}\n" + layers;
        }
    }
}