using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Infiltration
{
    public class Infiltration : MonoBehaviour
    {
        private struct Flow
        {
            public GridCell From;
            public GridCell To;
            public float Amount;
            public float Quality;
            public float Available;
            public float Room;
            public bool IsDown;
        }

        private readonly List<Flow> _flows = new List<Flow>();
        private readonly Dictionary<GridCell, float> _outTotal = new Dictionary<GridCell, float>();
        private readonly Dictionary<GridCell, float> _inTotal = new Dictionary<GridCell, float>();

        // Used this when not know that file not know capacity of tile and not want to reference to tile prpperties.
        public float AddMoisture(GridCell cell, float amount, float quality = 1f)
        {
            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null || !cell.HasTerrain) return 0f;
            if (!props.TryGetEntry(cell.Terrain, out TileEntry entry)) return 0f;
            return cell.AddMoisture(amount, quality, entry.Capacity);
        }

        // Water into the block under it.
        public float AbsorbFromSurface(Vector3Int waterPos)
        {
            WaterCell waterCell = WaterManager.Instance.GetWaterCell(waterPos);
            if (waterCell == null) return 0f;
            float available = waterCell.GetWaterAmount();
            if (available <= 0f) return 0f;

            Vector3Int tilePos = waterPos + TileDirection.DownDirection;
            if (!GridManager.Instance.TryGetCell(tilePos, out GridCell tileCell) || !tileCell.HasTerrain) return 0f;

            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null || !props.TryGetEntry(tileCell.Terrain, out TileEntry entry)) return 0f;

            float rate = TileProperties.InfiltrationTilesPerHour(entry, tileCell.Moisture) * InfiltrationManager.Instance.RateMultiplier;
            float wanted = Mathf.Min(available, Mathf.Min(rate, entry.Capacity - tileCell.Moisture));
            if (wanted <= 0f) return 0f;

            float quality = waterCell.GetQuality();

            // What ConsumeWater really removed is what the block receives.
            float removed = WaterManager.Instance.ConsumeWater(waterPos, wanted);
            if (removed <= 0f) return 0f;

            AddMoisture(tileCell, removed, quality);
            return removed;
        }

        public void MoveThroughSoil(out float movedDown, out float movedSideways)
        {
            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null)
            {
                movedDown = 0f;
                movedSideways = 0f;
                return;
            }

            _flows.Clear();
            foreach (GridCell cell in GridManager.Instance.GetAllCells())
            {
                if (cell.Moisture <= 0f || !cell.HasTerrain || !props.TryGetEntry(cell.Terrain, out TileEntry entry)) continue;
                PlanDown(cell, entry, _flows);
                PlanSideways(cell, entry, _flows);
            }
            ApplyFlows(_flows, out movedDown, out movedSideways);
        }

        // Moisture go down
        private void PlanDown(GridCell cell, TileEntry entry, List<Flow> flows)
        {
            float excess = cell.Moisture - entry.SpecificRetention;
            if (excess <= 0f) return;

            Vector3Int belowPos = cell.Position + TileDirection.DownDirection;
            if (!GridManager.Instance.TryGetCell(belowPos, out GridCell below) || !below.HasTerrain) return;

            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null || !props.TryGetEntry(below.Terrain, out TileEntry belowEntry)) return;

            float rate = TileProperties.InfiltrationTilesPerHour(belowEntry, below.Moisture) * InfiltrationManager.Instance.RateMultiplier;
            AddFlow(flows, cell, below, belowEntry, Mathf.Min(excess, rate), true);
        }

        // Sideways
        private void PlanSideways(GridCell cell, TileEntry entry, List<Flow> flows)
        {
            if (entry.Porosity <= 0f) return;
            float wetness = cell.Moisture / entry.Porosity;

            TileProperties props = InfiltrationManager.Instance.Properties;
            if (props == null) return;

            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            {
                var neighbourPos = new Vector3Int(cell.Position.x + dir.x, cell.Position.y + dir.y, cell.Position.z);
                if (!GridManager.Instance.TryGetCell(neighbourPos, out GridCell neighbour) || !neighbour.HasTerrain) continue;   // no block here, the water stays
                if (!props.TryGetEntry(neighbour.Terrain, out TileEntry neighbourEntry) || neighbourEntry.Porosity <= 0f) continue;

                float difference = wetness - neighbour.Moisture / neighbourEntry.Porosity;
                if (difference <= 0f) continue;

                // The tighter of the two blocks sets the pace.
                float conductivity = Mathf.Min(TileProperties.LateralTilesPerHour(entry), TileProperties.LateralTilesPerHour(neighbourEntry));
                float amount = conductivity * InfiltrationManager.Instance.RateMultiplier * difference;

                amount = Mathf.Min(amount, difference * Mathf.Min(entry.Porosity, neighbourEntry.Porosity) * 0.25f);
                AddFlow(flows, cell, neighbour, neighbourEntry, amount, false);
            }
        }

        private static void AddFlow(List<Flow> flows, GridCell source, GridCell target, TileEntry targetEntry, float amount, bool isDown)
        {
            if (amount <= 0f) return;
            flows.Add(new Flow
            {
                From = source,
                To = target,
                Amount = amount,
                Quality = source.Quality,
                Available = source.Moisture,
                Room = targetEntry.Capacity - target.Moisture,
                IsDown = isDown
            });
        }

        private void ApplyFlows(List<Flow> flows, out float movedDown, out float movedSideways)
        {
            _outTotal.Clear();
            _inTotal.Clear();
            foreach (Flow flow in flows)
            {
                _outTotal.TryGetValue(flow.From, out float o);
                _outTotal[flow.From] = o + flow.Amount;
                _inTotal.TryGetValue(flow.To, out float i);
                _inTotal[flow.To] = i + flow.Amount;
            }

            movedDown = 0f;
            movedSideways = 0f;
            foreach (Flow flow in flows)
            {
                float scale = 1f;
                if (_outTotal[flow.From] > flow.Available) scale = Mathf.Min(scale, flow.Available / _outTotal[flow.From]);
                if (_inTotal[flow.To] > flow.Room) scale = Mathf.Min(scale, Mathf.Max(0f, flow.Room) / _inTotal[flow.To]);

                float amount = flow.Amount * scale;
                if (amount <= 0f) continue;

                // If the target can't hold all of it, the rest goes back to the source.
                float taken = flow.From.ReduceMoisture(amount);
                float added = AddMoisture(flow.To, taken, flow.Quality);
                AddMoisture(flow.From, taken - added, flow.Quality);
                if (flow.IsDown) movedDown += added; else movedSideways += added;
            }
        }
    }
}