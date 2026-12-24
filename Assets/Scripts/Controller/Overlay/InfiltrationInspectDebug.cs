using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Infiltration;
using Hydrosphere.Tilemaps;
using Hydrosphere.Water;
using Hydrosphere.Weather;

namespace Hydrosphere.Controller
{
    // InspectController:
    // Check infiltration per column: press O
    // Add moisture mode (tile): press P
    // Reduce water mode (water tile): press K
    public class InfiltrationInspectDebug
    {
        public enum Mode { Check, AddMoisture, ReduceWater }

        private const float k_AddAmount = 0.5f;
        private const float k_ReduceTo = 0.2f;

        private Mode _mode;
        // Every column inside the map.
        private readonly List<Vector3Int> _columns = new List<Vector3Int>();
        private bool _armed;

        // Same key again turns it off.
        public void Toggle(Mode mode)
        {
            TilePickerController picker = TilePickerController.Instance;
            if (picker == null) return;

            if (picker.IsPicking && _mode == mode)
            {
                picker.CancelPick();
                _armed = false;
                Debug.Log("[InfiltrationDebug] OFF");
                return;
            }

            if (picker.IsPicking) picker.CancelPick();
            _mode = mode;
            if (Arm()) Debug.Log($"[InfiltrationDebug] ON, mode {mode}");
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
            var column = new Vector2Int(cell.x, cell.y);
            switch (_mode)
            {
                case Mode.AddMoisture: Debug.Log(AddMoisture(column)); break;
                case Mode.ReduceWater: Debug.Log(ReduceWater(column)); break;
                default: Debug.Log(Describe(column)); break;
            }
            Arm();
        }

        private void CollectColumns()
        {
            GridManager grid = GridManager.Instance;
            if (grid == null || TileManager.Instance == null) return;

            BoundsInt bounds = TileManager.Instance.GridTilemapBounds();
            for (int x = bounds.xMin; x < bounds.xMax; x++)
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    if (!grid.IsInsideMap(new Vector2Int(x, y))) continue;

                    // Every level, so a column stays clickable when its ground or water height changes
                    for (int z = TileManager.Instance.MinElevation; z <= TileManager.Instance.MaxElevation; z++)
                        _columns.Add(new Vector3Int(x, y, z));
                }
        }

        // Adds moisture to the block.
        private static string AddMoisture(Vector2Int column)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) return "[InfiltrationDebug] Not ready: GridManager is missing.";

            int top = grid.GetColumnHeights(column).Top;
            if (!grid.TryGetCell(new Vector3Int(column.x, column.y, top), out GridCell cell) || !cell.HasTerrain)
                return $"[InfiltrationDebug] ({column.x}, {column.y}) no block at top z = {top}";

            InfiltrationManager infiltration = InfiltrationManager.Instance;
            if (infiltration == null) return "[InfiltrationDebug] Not ready: InfiltrationManager is missing.";

            float added = infiltration.AddMoisture(cell, k_AddAmount);
            return $"[InfiltrationDebug] ({column.x}, {column.y}) z = {top} [{cell.Terrain}] added {added:F3} of {k_AddAmount:F3}, moisture now {cell.Moisture:F3}";
        }

        private static string ReduceWater(Vector2Int column)
        {
            GridManager grid = GridManager.Instance;
            WaterManager waterManager = WaterManager.Instance;
            if (grid == null || waterManager == null) return "[InfiltrationDebug] Not ready: GridManager or WaterManager is missing.";

            int top = grid.GetColumnHeights(column).Top;
            var pos = new Vector3Int(column.x, column.y, top);
            GridCell waterCell = waterManager.GetWaterCell(pos);
            if (waterCell == null) return $"[InfiltrationDebug] ({column.x}, {column.y}) no water on top at z = {top}";

            float removed = waterManager.ConsumeWater(pos, waterCell.WaterAmount - k_ReduceTo);
            float left = waterManager.GetWaterAmount(pos, out float amount) ? amount : 0f;
            return $"[InfiltrationDebug] ({column.x}, {column.y}) z = {top} water removed {removed:F3}, water now {left:F3}";
        }

        // Ground evaporation lives in WeatherManager now.
        private static float LastGroundEvaporated()
            => WeatherManager.Instance != null ? WeatherManager.Instance.LastGroundEvaporated : 0f;

        private static string Describe(Vector2Int column)
        {
            InfiltrationManager infiltration = InfiltrationManager.Instance;
            GridManager grid = GridManager.Instance;
            WaterManager waterManager = WaterManager.Instance;
            if (infiltration == null || infiltration.Properties == null || grid == null || TileManager.Instance == null || waterManager == null)
                return "[InfiltrationDebug] Not ready: InfiltrationManager (with TileProperties), GridManager or WaterManager is missing.";

            var tiles = TileManager.Instance;
            ColumnHeights surface = GridManager.Instance.GetColumnHeights(column);

            var layers = new StringBuilder();
            float moistureTotal = 0f;
            float waterTotal = 0f;

            for (int z = tiles.MaxElevation; z >= tiles.MinElevation; z--)
            {
                var pos = new Vector3Int(column.x, column.y, z);
                bool hasBlock = grid.TryGetCell(pos, out GridCell cell) && cell.HasTerrain;
                GridCell waterCell = waterManager.GetWaterCell(pos);
                float water = waterCell != null ? waterCell.WaterAmount : 0f;
                bool hasWater = water > 0f;
                if (!hasBlock && !hasWater) continue;

                layers.Append($"  z = {z,2}  ").Append(hasBlock ? $"[{cell.Terrain}]": "(no block)");

                if (hasWater)
                {
                    waterTotal += water;
                    layers.Append($" water = {water:F3} (q {waterCell.WaterQuality:F2})  ");
                }

                if (hasBlock)
                {
                    moistureTotal += cell.Moisture;
                    layers.Append($" moisture = {cell.Moisture:F3} (q {cell.Quality:F2})  ");
                }

                layers.AppendLine();
            }

            string surfaceTerrain = grid.TryGetCell(new Vector3Int(column.x, column.y, surface.Top), out GridCell top) && top.HasTerrain ? top.Terrain.ToString() : "none";

            return $"[InfiltrationDebug] ({column.x}, {column.y}) top z = {surface.Top} ({surfaceTerrain}) | Total in this columns >> moisture {moistureTotal:F3} | water {waterTotal:F3} | " +
                   $"last hour: tiles absorb {infiltration.LastAbsorbed:F3}, tiles to tiles down {infiltration.LastMovedDown:F3}, tiles to tiles sideway {infiltration.LastMovedSideways:F3}, back to water {infiltration.LastReturned:F3}, seeped out {infiltration.LastSeeped:F3}, ground evaporation {LastGroundEvaporated():F3}\n" + layers;
        }
    }
}