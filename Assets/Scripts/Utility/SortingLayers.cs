using UnityEngine;

/// <summary>
/// Centralized reference for project Sorting Layers to prevent magic strings and typos.
/// </summary>

namespace Hydrosphere.Utility
{
    public static class SortingLayers
    {
        public const string Default = "Default";
        public const string WaterLayer = "Water Layer";
        public const string GameSpriteLayer = "Game Graphic Layer";
        public const string StructureLayer = "Structure Layer";
        public const string PreviewObjectLayer = "Preview Object Layer";
        public const string LaborLayer = "Labor Layer";
        public const string WeatherLayer = "Weather Layer";
        public const string UILayer = "UI Layer";

        // Pre-cached IDs for efficient renderer assignment without string lookups
        public static readonly int DefaultId = SortingLayer.NameToID(Default);
        public static readonly int WaterLayerId = SortingLayer.NameToID(WaterLayer);
        public static readonly int GameSpriteId = SortingLayer.NameToID(GameSpriteLayer);
        public static readonly int StructureLayerId = SortingLayer.NameToID(StructureLayer);
        public static readonly int PreviewObjectLayerId = SortingLayer.NameToID(PreviewObjectLayer);
        public static readonly int LaborLayerId = SortingLayer.NameToID(LaborLayer);
        public static readonly int WeatherLayerId = SortingLayer.NameToID(WeatherLayer);
        public static readonly int UILayerId = SortingLayer.NameToID(UILayer);
    }
}