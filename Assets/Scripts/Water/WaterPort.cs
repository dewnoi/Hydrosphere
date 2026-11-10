using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.GridSystem;
using Hydrosphere.Tilemaps;

namespace Hydrosphere.Water
{
    public class WaterPort
    {
        private readonly List<Vector3Int> _candidates;

        public IReadOnlyList<Vector3Int> Candidates => _candidates;
        public Vector3Int? InputCell { get; private set; }
        public Vector3Int? OutputCell { get; private set; }

        public WaterPort(Vector2Int size, Vector2Int origin, int margin)
        {
            _candidates = new List<Vector3Int>();
            foreach (Vector2Int cell in DirectionUtility.GetAreaCells(size, origin, margin))
            {
                if (GridManager.Instance != null && !GridManager.Instance.IsInsideMap(cell)) continue;
                _candidates.Add(new Vector3Int(cell.x, cell.y, 0));
            }
        }

        // check whether the candidate is legit, instead of just keep the initially legit one.
        public static bool IsAvailable(Vector3Int cell)
            => GridManager.Instance == null || !GridManager.Instance.IsSurfaceOccupied(new Vector2Int(cell.x, cell.y));

        public bool TrySetInputCell(Vector3Int cell)
        {
            if (!_candidates.Contains(cell) || cell == OutputCell || !IsAvailable(cell))
            {
                Debug.Log($"[WaterPort] cannot SetInput at {cell}");
                return false;
            }
            InputCell = cell;
            Debug.Log($"[WaterPort] SetInput at {cell}");
            return true;
        }

        public bool TrySetOutputCell(Vector3Int cell)
        {
            if (!_candidates.Contains(cell) || cell == InputCell || !IsAvailable(cell))
            {
                Debug.Log($"[WaterPort] cannot SetOutput at {cell}");
                return false;
            }
            OutputCell = cell;
            Debug.Log($"[WaterPort] SetOutput at {cell}");
            return true;
        }

        // False when a structure has been built on the output tile since it was picked.
        public bool IsOutputFree => OutputCell != null && IsAvailable(OutputCell.Value);

        public void ClearInputCell() => InputCell = null;
        public void ClearOutputCell() => OutputCell = null;

        public float Consume(float amount)
        {
            if (InputCell == null || WaterManager.Instance == null) return 0f;

            float remaining = amount;
            float received = WaterManager.Instance.ConsumeWater(InputCell.Value, remaining);
            remaining -= received;

            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            {
                if (remaining <= 0f) break;

                float fromNeighbor = WaterManager.Instance.ConsumeWater(InputCell.Value + dir, remaining);
                received += fromNeighbor;
                remaining -= fromNeighbor;
            }

            return received;
        }

        public float Return(float amount, float quality = 1f)
        {
            if (amount <= 0f || OutputCell == null || WaterManager.Instance == null) return 0f;

            float remaining = amount;
            float accepted = 0f;
            Vector3Int cell = OutputCell.Value;
            int maxElevation = TileManager.Instance.MaxElevation;

            while (remaining > 0f)
            {
                // A structure on the output stops the water here, so it doesn't float on top of it
                if (!WaterManager.Instance.CanTakeWater(cell))
                {
                    Debug.Log($"[WaterPort] Output at {cell} is blocked, lost {remaining}");
                    break;
                }

                float placed = WaterManager.Instance.ReturnWater(cell, remaining, quality);
                accepted += placed;
                remaining -= placed;

                if (remaining <= 0f) break;

                if (cell.z >= maxElevation)
                {
                    Debug.Log($"[WaterPort] Excess water has nowhere to go, lost {remaining} at {cell}");
                    break;
                }

                cell += TileDirection.UpDirection;
                Debug.Log($"[WaterPort] Excess water overflowed to upper tile at {cell}");
            }

            return accepted;
        }
    }
}
