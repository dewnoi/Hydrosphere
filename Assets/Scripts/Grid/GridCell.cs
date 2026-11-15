using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.GridSystem
{
    // Everything at one (x, y, z) position: the ground type and the surface water.
    // Z *is* the elevation — no separate elevation field.
    public class GridCell
    {
        public const float FullWater = 1f;
        private const float k_MinimumWater = 0.0001f;   // Less than this counts as dry
        private const float k_CleanWater = 1f;

        private readonly Vector3Int _position;
        private TerrainType _terrain = TerrainType.Empty;
        private float _waterAmount; // 0 = dry, 1 = full block
        private float _waterQuality = k_CleanWater;     // 1 = clean, 0 = dirty
        private float _moisture;                        // Water inside the ground block, same unit as WaterAmount
        private float _quality = 1f;                    // Quality of that moisture, 1 = clean, 0 = dirty

        // Cell without ground, for water to fill.
        public GridCell(Vector3Int position) { _position = position; }

        // Ground cell. Runs the constructor above first so the position is set.
        public GridCell(Vector3Int position, TerrainType terrain) : this(position)
        {
            SetTerrain(terrain);
        }
        
        public Vector3Int Position => _position;
        public TerrainType Terrain => _terrain;
        public bool HasTerrain => _terrain != TerrainType.Empty;

        public float WaterAmount => _waterAmount;
        public float WaterQuality => _waterQuality;
        public bool HasWater => _waterAmount > 0f;

        public float Moisture => _moisture;
        public float Quality => _quality;

        // Surface water only sits in cells without ground.
        public bool CanHoldWater => !HasTerrain;

        // Nothing left in the cell, so GridManager can remove it.
        public bool IsEmpty => !HasTerrain && !HasWater;

        public void SetTerrain(TerrainType terrain) => _terrain = terrain;

        public void ClearTerrain() => _terrain = TerrainType.Empty;
        // Change water through WaterManager, which also redraws the tile.

        // Returns how much was actually added.
        public float AddWater(float amount, float incomingQuality)
        {
            if (amount <= 0f) return 0f;

            float accepted = Mathf.Min(amount, FullWater - _waterAmount);
            if (accepted <= 0f) return 0f;

            _waterQuality = (_waterAmount * _waterQuality + accepted * incomingQuality) / (_waterAmount + accepted);
            _waterAmount += accepted;
            return accepted;
        }

        public float AddWater(float amount) => AddWater(amount, _waterQuality);

        // Returns how much was actually removed.
        public float RemoveWater(float amount)
        {
            if (amount <= 0f) return 0f;

            float removed = Mathf.Min(amount, _waterAmount);
            SetWaterAmount(_waterAmount - removed);
            return removed;
        }

        // Tiny leftovers snap to zero, and a dry cell starts clean again.
        public void SetWaterAmount(float amount)
        {
            _waterAmount = Mathf.Max(0f, amount);

            if (_waterAmount <= k_MinimumWater)
            {
                _waterAmount = 0f;
                _waterQuality = k_CleanWater;
            }
        }

        // Ignored while the cell is dry.
        public void SetWaterQuality(float quality)
        {
            if (HasWater)
                _waterQuality = Mathf.Clamp01(quality);
        }

        // Returns how much was really added.
        public float AddMoisture(float amount, float quality, float capacity)
        {
            if (amount <= 0f || !HasTerrain || _moisture >= capacity) return 0f;

            float added = Mathf.Min(amount, capacity - _moisture);
            
            _quality = (_moisture * _quality + added * Mathf.Clamp01(quality)) / (_moisture + added);
            _moisture += added;
            return added;
        }

        // Returns how much was really taken.
        public float ReduceMoisture(float amount)
        {
            if (amount <= 0f || _moisture <= 0f) return 0f;

            float taken = Mathf.Min(amount, _moisture);
            _moisture -= taken;
            return taken;
        }
    }
}
