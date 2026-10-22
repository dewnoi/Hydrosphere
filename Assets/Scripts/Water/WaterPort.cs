using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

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
                _candidates.Add(new Vector3Int(cell.x, cell.y, 0));
        }

        public bool TrySetInputCell(Vector3Int cell)
        {
            if (!_candidates.Contains(cell))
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
            if (!_candidates.Contains(cell))
            {
                Debug.Log($"[WaterPort] cannot SetOuput at {cell}");
                return false;
            }
            OutputCell = cell;
            Debug.Log($"[WaterPort] SetOuput at {cell}");
            return true;
        }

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
            if (OutputCell == null || WaterManager.Instance == null) return 0f;
            return WaterManager.Instance.ReturnWater(OutputCell.Value, amount, quality);
        }
    }
}
