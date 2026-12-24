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
        private readonly List<Vector3Int> _areaCells;

        // for 3 dimension candidate
        private readonly int _baseHeight;
        private readonly int _reachDown;
        private readonly int _reachUp;

        public IReadOnlyList<Vector3Int> Candidates => _candidates;
        public IReadOnlyList<Vector3Int> AreaCells => _areaCells;
        public Vector3Int? InputCell { get; private set; }
        public Vector3Int? OutputCell { get; private set; }

        public WaterPort(Vector2Int size, Vector2Int origin, int margin, int reachDown = 1, int reachUp = 1)
        {
            _candidates = new List<Vector3Int>();
            _areaCells = new List<Vector3Int>();
            _reachDown = Mathf.Max(0, reachDown);
            _reachUp = Mathf.Max(0, reachUp);

            if (GridManager.Instance == null) return; 

            int height = GridManager.Instance.GetGroundHeight(origin);            
            _baseHeight = height;

            foreach (Vector2Int cell in DirectionUtility.GetAreaCells(size, origin, margin))
            {
                if (!GridManager.Instance.IsInsideMap(cell)) continue;
                _areaCells.Add(new Vector3Int(cell.x, cell.y, height));

                for (int z = height - _reachDown; z <= height + _reachUp; z++)
                    _candidates.Add(new Vector3Int(cell.x, cell.y, z));
            }

        }

        // check whether the candidate is legit, instead of just keep the initially legit one.
        public static bool IsAvailable(Vector3Int cell)
            => GridManager.Instance == null || !GridManager.Instance.IsSurfaceOccupied(new Vector2Int(cell.x, cell.y));

        public bool CanSetInput(Vector3Int cell) => CanSet(cell, OutputCell);
        public bool CanSetOutput(Vector3Int cell) => CanSet(cell, InputCell);

        private bool CanSet(Vector3Int cell, Vector3Int? other)
            => _candidates.Contains(cell) && IsAvailable(cell)
            && !(other.HasValue && other.Value.x == cell.x && other.Value.y == cell.y);

        public bool TrySetInputCell(Vector3Int cell)
        {
            if (!CanSetInput(cell))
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
            if (!CanSetOutput(cell))
            {
                Debug.Log($"[WaterPort] cannot SetOutput at {cell}");
                return false;
            }
            OutputCell = cell;
            Debug.Log($"[WaterPort] SetOutput at {cell}");
            return true;
        }

        public void ClearInputCell() => InputCell = null;
        public void ClearOutputCell() => OutputCell = null;

        public float Consume(float amount)
        {
            if (InputCell == null || WaterManager.Instance == null) return 0f;

            Vector2Int input = new Vector2Int(InputCell.Value.x, InputCell.Value.y);
            float received = ConsumeFromColumn(input, amount);

            foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            {
                if (received >= amount) break;
                received += ConsumeFromColumn(input + new Vector2Int(dir.x, dir.y), amount - received);
            }

            return received;
        }

        public bool HasWaterInArea(float minAmount = 0f)
        {
            foreach (Vector3Int cell in _areaCells)
                if (GetColumnWater(new Vector2Int(cell.x, cell.y)) > minAmount) return true;

            return false;
        }

        public float GetColumnWater(Vector2Int column)
        {
            if (!TryGetWaterRange(column, out int bottom, out int top)) return 0f;

            float total = 0f;
            for (int z = bottom; z <= top; z++)
                if (WaterManager.Instance.GetWaterAmount(new Vector3Int(column.x, column.y, z), out float water))
                    total += water;

            return total;
        }

        // Surface first
        private float ConsumeFromColumn(Vector2Int column, float amount)
        {
            if (amount <= 0f || !TryGetWaterRange(column, out int bottom, out int top)) return 0f;

            float received = 0f;
            for (int z = top; z >= bottom && received < amount; z--)
                received += WaterManager.Instance.ConsumeWater(new Vector3Int(column.x, column.y, z), amount - received);

            return received;
        }

        // Water sits above the ground, read heights now so digging after placement works.
        // Limited to the reach window around port base height.
        private bool TryGetWaterRange(Vector2Int column, out int bottom, out int top)
        {
            bottom = top = 0;
            if (GridManager.Instance == null || WaterManager.Instance == null) return false;

            ColumnHeights heights = GridManager.Instance.GetColumnHeights(column);
            if (!heights.IsFlooded) return false;

            bottom = Mathf.Max(heights.Ground + 1, _baseHeight - _reachDown);
            top = Mathf.Min(heights.Top, _baseHeight + _reachUp);
            return bottom <= top;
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
                if (!WaterManager.Instance.IsInsideMap(cell))
                {
                    Debug.Log($"[WaterPort] Output at {cell} is outside the map, lost {remaining}");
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
