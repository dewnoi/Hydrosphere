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

        [Header("Capacity")]
        // Capacity is Porosity in the hydrosphere course.
        [Tooltip("n. Most water one block can hold.")]
        [Range(0f, 1f)] public float Capacity;

        [Tooltip("Sr, specific retention. Water the block keeps against gravity.")]
        [Range(0f, 1f)] public float SpecificRetention;

        [Header("Sideways Ratio")]
        [Tooltip("How fast water moves sideways compared with the block's saturated rate (Ic). 1 = same, below 1 = slower, above 1 = faster. 0 = no sideways flow.")]
        [Min(0f)] public float LateralRatio;
    }

    [CreateAssetMenu(menuName = "Hydrosphere/Tile Properties", fileName = "TileProperties")]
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

            float wetness = entry.Capacity > 0f ? Mathf.Clamp01(moisture / entry.Capacity) : 1f;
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
                if (entry.Capacity <= 0f && (entry.InitialRate > 0f || entry.FinalRate > 0f))
                    Debug.LogWarning($"[TileProperties] {name}: {entry.Terrain} has infiltration rates but Capacity is 0, it will hold no water.", this);
                _lookup[entry.Terrain] = entry;
            }
        }

        // Drop the cached lookup to make it change while in play mode.
        private void OnValidate() => _lookup = null;

        private void Reset() => FillDefaults();

        [ContextMenu("Fill Default Values")]
        private void FillDefaults()
        {
            _entries = new List<TileEntry>
            {
                //   terrain             Io     Ic    k    n     Sr    sideRatio
                Make(TerrainType.Sandy,    25f,  2.5f, 4f, 0.40f, 0.10f, 0.3f),
                Make(TerrainType.Loam,      2f,  0.8f, 4f, 0.45f, 0.25f, 1.0f),
                Make(TerrainType.Clay,    0.1f, 0.01f, 4f, 0.45f, 0.40f, 2.0f),
                Make(TerrainType.Concrete,  0f,  0f,   0f, 0f,    0f,    0f),
                Make(TerrainType.Bedrock,   0f,  0f,   0f, 0f,    0f,    0f),
            };
            _lookup = null;
        }

        private static TileEntry Make(TerrainType terrain, float io, float ic, float k, float capacity, float retention, float lateralRatio)
            => new TileEntry
            {
                Terrain = terrain,
                InitialRate = io,
                FinalRate = ic,
                DecayK = k,
                Capacity = capacity,
                SpecificRetention = retention,
                LateralRatio = lateralRatio
            };
    }
}