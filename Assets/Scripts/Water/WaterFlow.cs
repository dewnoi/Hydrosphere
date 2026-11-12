using System;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Water
{
    // Water leaving a cell this tick: where it goes and how much.
    public readonly struct Outflow
    {
        public readonly Vector3Int Source;
        public readonly Vector3Int Target;
        public readonly float Amount;

        public Outflow(Vector3Int source, Vector3Int target, float amount)
        {
            Source = source;
            Target = target;
            Amount = amount;
        }

        public Outflow Scaled(float scale) => new Outflow(Source, Target, Amount * scale);
    }

    // A WaterGate on a cell: water only leaves in one direction, at a fraction of the normal rate.
    public readonly struct WaterLimiter
    {
        public readonly float FlowRatio;
        public readonly Vector3Int OutflowDirection;

        public WaterLimiter(float flowRatio, Vector3Int outflowDirection)
        {
            FlowRatio = flowRatio;
            OutflowDirection = outflowDirection;
        }
    }

    // The flow rules for one cell. Holds no data between ticks: it reads the water in GridCell
    // and returns where that water wants to go. WaterManager adds up and applies the result.
    public static class WaterFlow
    {
        private const float k_HorizontalFlowRatio = 0.25f;  // Share of the level difference moved sideways per tick
        private const float k_VerticalFlowRatio = 0.9f;     // Share of the room below filled per tick
        private const float k_WaterLevelEpsilon = 0.01f;

        // Works out the outflows of one cell and adds them to result.
        // getFlowCell: the cell at a position if water can flow between it and us this tick
        //              (it has water, or it is in this tick's batch), otherwise null.
        // limiter is the WaterGate on this cell, if any.
        // Gravity first: water falls before it spreads, and only what doesn't fall can go sideways.
        // Water going over a ledge moves into the air cell next to it, then falls one level per tick,
        // so it pours down the cliff like a waterfall.
        public static void CalculateOutflows(GridCell cell, Func<Vector3Int, GridCell> getFlowCell,
                                             WaterLimiter? limiter, List<Outflow> result)
        {
            float water = cell.WaterAmount;
            if (water <= 0f) return;

            Vector3Int position = cell.Position;
            int firstOutflow = result.Count;
            float flowRatio = limiter.HasValue ? limiter.Value.FlowRatio : 1f;

            // Downward flow. A gated cell only lets water out through the gate.
            Vector3Int belowPosition = position + TileDirection.DownDirection;
            GridCell below = getFlowCell(belowPosition);
            if (!limiter.HasValue && below != null)
            {
                float room = GridCell.FullWater - below.WaterAmount;
                if (room > 0f)
                {
                    float amount = Mathf.Min(water, room) * k_VerticalFlowRatio;
                    result.Add(new Outflow(position, belowPosition, amount));
                    water -= amount; // Only the water that didn't fall is left to spread
                }
            }

            // Horizontal flow, from the higher level to the lower one.
            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            {
                if (limiter.HasValue && dir != limiter.Value.OutflowDirection)
                    continue;

                Vector3Int neighborPosition = position + dir;
                GridCell neighbor = getFlowCell(neighborPosition);
                if (neighbor == null)
                    continue;

                float difference = water - neighbor.WaterAmount;
                if (difference <= k_WaterLevelEpsilon)
                    continue; // Level, or the neighbor is higher; then the neighbor pushes water to us instead

                float amount = Mathf.Min(difference * k_HorizontalFlowRatio * flowRatio, water);
                if (amount <= 0f)
                    continue; // A closed WaterGate lets nothing through

                result.Add(new Outflow(position, neighborPosition, amount));
            }

            // Never send out more water than the cell has.
            float total = 0f;
            for (int i = firstOutflow; i < result.Count; i++)
                total += result[i].Amount;

            if (total > cell.WaterAmount)
            {
                float scale = cell.WaterAmount / total;
                for (int i = firstOutflow; i < result.Count; i++)
                    result[i] = result[i].Scaled(scale);
            }
        }
    }
}
