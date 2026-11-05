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
        private const float k_MinFlowAmount = 0.0f;
        private const float k_HorizontalFlowRatio = 0.25f;  // Share of the level difference moved sideways per tick
        private const float k_VerticalFlowRatio = 0.9f;     // Share of the room below filled per tick
        private const float k_WaterLevelEpsilon = 0.01f;

        // Works out the outflows of one cell and adds them to result.
        // getFlowCell: the cell at a position if water can flow between it and us this tick
        //              (it has water, or it is in this tick's batch), otherwise null.
        // getAnyCell:  the cell at a position if one exists, otherwise null (empty air).
        // limiter is the WaterGate on this cell, if any. dropOverLedges turns on waterfalls,
        // and floor is the lowest level water can reach.
        public static void CalculateOutflows(GridCell cell, Func<Vector3Int, GridCell> getFlowCell, Func<Vector3Int, GridCell> getAnyCell,
                                             WaterLimiter? limiter, bool dropOverLedges, int floor, List<Outflow> result)
        {
            float water = cell.WaterAmount;
            if (water <= k_MinFlowAmount) return;

            Vector3Int position = cell.Position;
            int firstOutflow = result.Count;
            float flowRatio = limiter.HasValue ? limiter.Value.FlowRatio : 1f;

            // Downward flow. A gated cell only lets water out through the gate.
            Vector3Int belowPosition = position + TileDirection.DownDirection;
            if (!limiter.HasValue && getFlowCell(belowPosition) != null)
            {
                Vector3Int landing = dropOverLedges ? FindLanding(belowPosition, getAnyCell, floor) : belowPosition;

                // Prefer gravity if there is room below.
                float room = GridCell.FullWater - WaterAt(landing, getAnyCell);
                if (room > 0f)
                {
                    float amount = Mathf.Min(water, room) * k_VerticalFlowRatio;
                    if (amount >= k_MinFlowAmount)
                        result.Add(new Outflow(position, landing, amount));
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
                if (amount < k_MinFlowAmount)
                    continue;

                // Over a ledge the water falls straight to where it lands, instead of hanging in the air.
                Vector3Int target = dropOverLedges ? FindLanding(neighborPosition, getAnyCell, floor) : neighborPosition;
                result.Add(new Outflow(position, target, amount));
            }

            // Never send out more water than the cell has.
            float total = 0f;
            for (int i = firstOutflow; i < result.Count; i++)
                total += result[i].Amount;

            if (total > water)
            {
                float scale = water / total;
                for (int i = firstOutflow; i < result.Count; i++)
                    result[i] = result[i].Scaled(scale);
            }
        }

        // Follows a falling drop from start down to where it stops. A dry cell lets the drop fall through
        // to the cell below, as long as that cell has no ground and isn't full and is above the floor.
        // Returns start itself when it already holds water or the cell below can't take water,
        // so water on flat ground flows exactly as before.
        public static Vector3Int FindLanding(Vector3Int start, Func<Vector3Int, GridCell> getAnyCell, int floor)
        {
            Vector3Int landing = start;

            while (WaterAt(landing, getAnyCell) <= 0f)
            {
                Vector3Int below = landing + TileDirection.DownDirection;
                if (below.z < floor)
                    break;

                GridCell belowCell = getAnyCell(below);
                if (belowCell != null && (!belowCell.CanHoldWater || belowCell.WaterAmount >= GridCell.FullWater))
                    break;

                landing = below;
            }

            return landing;
        }

        // Water at a position; no cell means empty air.
        private static float WaterAt(Vector3Int position, Func<Vector3Int, GridCell> getAnyCell)
        {
            GridCell cell = getAnyCell(position);
            return cell != null ? cell.WaterAmount : 0f;
        }
    }
}
