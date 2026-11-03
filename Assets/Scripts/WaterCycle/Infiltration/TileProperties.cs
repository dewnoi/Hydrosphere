using System;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Water;

namespace Hydrosphere.Infiltration
{
    // Water amounts use the same unit as WaterCell.
    [Serializable]
    public struct TileEntry
    {
        public TerrainType Terrain;

        [Header("Infiltration rate")]
        [Tooltip("Io. Rate into a completely dry block, in cm/hr.")]
        [Min(0f)] public float InitialRate;

        [Tooltip("Ic. Rate the block settles at when it is wet, in cm/hr.")]
        [Min(0f)] public float FinalRate;

        [Tooltip("k. How fast the rate falls from Io to Ic as the block fills. Higher = drops sooner.")]
        [Min(0f)] public float DecayK;

        [Header("Storage.")]
        [Tooltip("n. Most water one block can hold.")]
        [Range(0f, 1f)] public float Porosity;

        [Tooltip("Sr, specific retention. Water the block keeps against gravity.")]
        [Range(0f, 1f)] public float SpecificRetention;

        [Header("Sideways")]
        [Tooltip("How fast water moves sideways compared with the block's saturated rate (Ic). 1 = same, below 1 = slower, above 1 = faster. 0 = no sideways flow.")]
        [Min(0f)] public float LateralRatio;

        public float Capacity => Porosity;
    }

    public class TileProperties : ScriptableObject
    {
        [SerializeField] private List<TileEntry> _entries = new List<TileEntry>();

        private Dictionary<TerrainType, TileEntry> _lookup;

        // False when the terrain has no entry, callers should treat that as water can't enter.
        public bool TryGetEntry(TerrainType terrain, out TileEntry entry)
        {
            if (_lookup == null) BuildLookup();
            return _lookup.TryGetValue(terrain, out entry);
        }

        // Horton: the rate starts at Io in a dry block and falls toward Ic as the block fills.
        public static float InfiltrationCmPerHour(TileEntry entry, float moisture)
        {
            if (entry.InitialRate <= 0f && entry.FinalRate <= 0f) return 0f;

            float wetness = entry.Porosity > 0f ? Mathf.Clamp01(moisture / entry.Porosity) : 1f;
            float initial = Mathf.Max(entry.InitialRate, entry.FinalRate);   // Io can't be below Ic
            return entry.FinalRate + (initial - entry.FinalRate) * Mathf.Exp(-entry.DecayK * wetness);
        }

        // Convert unit to tile/hrs
        public static float InfiltrationTilesPerHour(TileEntry entry, float moisture)
            => InfiltrationCmPerHour(entry, moisture) / 100f / WaterManager.TileMaxDepthMeters;

        // Convert unit to tile/hrs for sideways
        public static float LateralTilesPerHour(TileEntry entry)
            => entry.FinalRate * entry.LateralRatio / 100f / WaterManager.TileMaxDepthMeters;

        private void BuildLookup()
        {
            _lookup = new Dictionary<TerrainType, TileEntry>();
            foreach (TileEntry entry in _entries)
            {
                if (_lookup.ContainsKey(entry.Terrain))
                    Debug.LogWarning($"[TileProperties] {name}: duplicate entry for {entry.Terrain}, the last one is used.", this);
                _lookup[entry.Terrain] = entry;
            }
        }

        // Drop the cached lookup to make it change while in play mode.
        private void OnValidate() => _lookup = null;
    }
}