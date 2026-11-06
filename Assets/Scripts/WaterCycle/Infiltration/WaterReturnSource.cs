using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Infiltration
{
    public class WaterReturnSource : MonoBehaviour
    {
        public float ReturnedThisHour { get; private set; }

        private Infiltration _infiltration;

        private readonly List<GridCell> _seepBuffer = new List<GridCell>();   // SeepFromFaces adds cells while we loop
        private readonly HashSet<Vector3Int> _seepPits = new HashSet<Vector3Int>();
        private readonly List<GridCell> _pitSides = new List<GridCell>();
        private readonly List<float> _pitAmounts = new List<float>();
        private readonly List<Vector3Int> _regionCells = new List<Vector3Int>();   // empty cells of the pit being checked
        private readonly HashSet<Vector3Int> _regionSet = new HashSet<Vector3Int>();
        private readonly HashSet<Vector3Int> _wallSet = new HashSet<Vector3Int>();

        private void Awake()
        {
            _infiltration = GetComponent<Infiltration>();
        }

        public void BeginHour() => ReturnedThisHour = 0f;

        public float ExchangeThroughSides(Vector3Int waterPos)
        {
            float total = 0f;
            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                total += ExchangeThroughSide(waterPos, waterPos + dir);
            return total;
        }

        // Side of a water cell against the block beside it. Same level only exchange between water and tiles
        private float ExchangeThroughSide(Vector3Int waterPos, Vector3Int tilePos)
        {
            WaterCell waterCell = WaterManager.Instance.GetWaterCell(waterPos);
            if (waterCell == null) return 0f;
            if (!GridManager.Instance.TryGetCell(tilePos, out GridCell tileCell) || !tileCell.HasTerrain) return 0f;

            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null || !props.TryGetEntry(tileCell.Terrain, out TileEntry entry)) return 0f;

            float drainableSpace = entry.Capacity - entry.SpecificRetention;   // Sy
            if (drainableSpace <= 0f) return 0f;

            float water = waterCell.GetWaterAmount();
            float waterLevel = Mathf.Min(water, 1f);
            float drainable = Mathf.Max(0f, tileCell.Moisture - entry.SpecificRetention);
            float soilLevel = Mathf.Clamp01(drainable / drainableSpace);
            float difference = waterLevel - soilLevel;

            if (difference > 0f)
            {
                // Losing
                float fillToRetention = Mathf.Max(0f, entry.SpecificRetention - tileCell.Moisture);
                float toEqualLevel = (drainableSpace * waterLevel - drainable) / (1f + drainableSpace);
                float rate = TileProperties.InfiltrationTilesPerHour(entry, tileCell.Moisture) * waterLevel * InfiltrationManager.Instance.RateMultiplier;
                float room = entry.Capacity - tileCell.Moisture;
                float wanted = Mathf.Min(Mathf.Min(water, rate), Mathf.Min(room, fillToRetention + toEqualLevel));
                if (wanted <= 0f) return 0f;

                float quality = waterCell.GetQuality();   // read first, the water cell is deleted when it runs dry
                float removed = WaterManager.Instance.ConsumeWater(waterPos, wanted);
                if (removed <= 0f) return 0f;

                float added = _infiltration.AddMoisture(tileCell, removed, quality);
                if (added < removed) WaterManager.Instance.ReturnWater(waterPos, removed - added, quality);
                return added;
            }

            if (difference < 0f)
            {
                // Gaining
                float toEqualLevel = (drainable - drainableSpace * waterLevel) / (1f + drainableSpace);
                float rate = TileProperties.LateralTilesPerHour(entry) * InfiltrationManager.Instance.RateMultiplier * -difference;
                float wanted = Mathf.Min(Mathf.Min(rate, toEqualLevel), Mathf.Min(drainable, 1f - water));
                if (wanted <= 0f) return 0f;

                float quality = tileCell.Quality;
                float taken = tileCell.ReduceMoisture(wanted);
                if (taken <= 0f) return 0f;

                float accepted = WaterManager.Instance.ReturnWater(waterPos, taken, quality);
                if (accepted < taken) _infiltration.AddMoisture(tileCell, taken - accepted, quality);
                ReturnedThisHour += accepted;
            }
            return 0f;
        }

        // Seepage, water seeps out of the walls into the pit, same level only
        public float SeepIntoPits()
        {
            GridManager grid = GridManager.Instance;
            _seepBuffer.Clear();
            _seepPits.Clear();
            foreach (GridCell cell in grid.GetAllCells())
                if (cell.HasTerrain && cell.Moisture > 0f) _seepBuffer.Add(cell);   // ReturnWater can add cells

            float total = 0f;
            foreach (GridCell cell in _seepBuffer)
            {
                foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                {
                    var pos = new Vector3Int(cell.Position.x + dir.x, cell.Position.y + dir.y, cell.Position.z);
                    if (_seepPits.Contains(pos)) continue;   // already part of a pit
                    total += SeepIntoPit(pos);
                }
            }
            return total;
        }

        private float SeepIntoPit(Vector3Int start)
        {
            GridManager grid = GridManager.Instance;
            if (!grid.IsInsideMap(new Vector2Int(start.x, start.y))) return 0f;
            if (grid.TryGetCell(start, out GridCell first) && !first.IsEmpty) return 0f;   // a block or water is already there

            // Empty neighbours join the pit
            _regionCells.Clear();
            _regionSet.Clear();
            _wallSet.Clear();
            _pitSides.Clear();
            _regionCells.Add(start);
            _regionSet.Add(start);
            _seepPits.Add(start);

            bool closed = true;
            for (int i = 0; i < _regionCells.Count; i++)
            {
                Vector3Int current = _regionCells[i];
                foreach (Vector3Int dir in TileDirection.HorizontalDirections)
                {
                    var next = new Vector3Int(current.x + dir.x, current.y + dir.y, current.z);
                    if (_regionSet.Contains(next) || _wallSet.Contains(next)) continue;

                    if (!grid.IsInsideMap(new Vector2Int(next.x, next.y))) { closed = false; continue; }   // runs off the map

                    if (!grid.TryGetCell(next, out GridCell nextCell) || nextCell.IsEmpty)
                    {
                        if (_regionCells.Count >= InfiltrationManager.Instance.MaxSeepageRegionSize) { closed = false; continue; }   // too big to be a pit
                        _regionCells.Add(next);
                        _regionSet.Add(next);
                        _seepPits.Add(next);
                    }
                    else if (nextCell.HasTerrain)
                    {
                        _wallSet.Add(next);
                        _pitSides.Add(nextCell);
                    }
                    else
                    {
                        closed = false;   // water is already there
                    }
                }
            }
            if (!closed) return 0f;

            // Every cell needs a full floor
            foreach (Vector3Int cellPos in _regionCells)
                if (!grid.TryGetCell(cellPos + TileDirection.DownDirection, out GridCell floor) || !IsFull(floor)) return 0f;

            TileProperties props = InfiltrationManager.Instance.Properties;

            // Every wall must be full
            _pitAmounts.Clear();
            float planned = 0f;
            foreach (GridCell wall in _pitSides)
            {
                if (!IsFull(wall)) return 0f;

                float amount = 0f;
                if (props != null && props.TryGetEntry(wall.Terrain, out TileEntry entry))
                {
                    float drainableSpace = entry.Capacity - entry.SpecificRetention;
                    if (drainableSpace > 0f)
                    {
                        float drainable = wall.Moisture - entry.SpecificRetention;
                        float excess = drainable - InfiltrationManager.Instance.SeepageThreshold * drainableSpace;
                        float rate = TileProperties.LateralTilesPerHour(entry) * InfiltrationManager.Instance.RateMultiplier * (drainable / drainableSpace);
                        amount = Mathf.Max(0f, Mathf.Min(excess, rate));
                    }
                }
                _pitAmounts.Add(amount);
                planned += amount;
            }
            // Not seep if too small amount
            if (planned < InfiltrationManager.Instance.MinSeepageBatch) return 0f;

            float taken = 0f;
            float qualitySum = 0f;
            for (int i = 0; i < _pitSides.Count; i++)
            {
                if (_pitAmounts[i] <= 0f) continue;

                float got = _pitSides[i].ReduceMoisture(_pitAmounts[i]);
                _pitAmounts[i] = got;
                taken += got;
                qualitySum += got * _pitSides[i].Quality;
            }
            if (taken <= 0f) return 0f;

            float quality = qualitySum / taken;
            float share = taken / _regionCells.Count;
            float accepted = 0f;
            foreach (Vector3Int cellPos in _regionCells)
                accepted += WaterManager.Instance.ReturnWater(cellPos, share, quality);

            // The rest goes back to the walls.
            float leftover = taken - accepted;
            if (leftover > 0f)
            {
                for (int i = 0; i < _pitSides.Count; i++)
                    if (_pitAmounts[i] > 0f) _infiltration.AddMoisture(_pitSides[i], _pitAmounts[i] * leftover / taken, _pitSides[i].Quality);
            }
            return accepted;
        }

        // Check water level which threshold
        private bool IsFull(GridCell cell)
        {
            if (!cell.HasTerrain) return false;
            if (cell.Terrain == TerrainType.Bedrock) return true;

            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null || !props.TryGetEntry(cell.Terrain, out TileEntry entry)) return false;
            if (entry.Capacity <= 0f) return true;

            float drainableSpace = entry.Capacity - entry.SpecificRetention;
            if (drainableSpace <= 0f) return cell.Moisture >= entry.Capacity;

            return (cell.Moisture - entry.SpecificRetention) / drainableSpace >= InfiltrationManager.Instance.SeepageThreshold;
        }
    }
}