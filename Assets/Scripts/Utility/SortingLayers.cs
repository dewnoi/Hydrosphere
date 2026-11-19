using UnityEngine;

/// <summary>
/// Centralized reference for project Sorting Layers to prevent magic strings and typos.
/// </summary>

namespace Hydrosphere.Utility
{
    public static class SortingLayers
    {
        public static readonly Vector3 StructureOffset = new Vector3 (0, 0, 0.01f); 
        public static readonly Vector3 LaborOffset = new Vector3 (0, 0, 0.02f); 

        public const string Default = "Default";
        public const string GameSpriteLayer = "Game Graphic Layer";
        public const string PreviewObjectLayer = "Preview Object Layer";
        public const string LaborLayer = "Labor Layer"; 
        public const string WeatherLayer = "Weather Layer";
        public const string UILayer = "UI Layer";

        // Pre-cached IDs for efficient renderer assignment without string lookups
        public static readonly int DefaultId = SortingLayer.NameToID(Default);
        public static readonly int GameSpriteLayerId = SortingLayer.NameToID(GameSpriteLayer);
        public static readonly int PreviewObjectLayerId = SortingLayer.NameToID(PreviewObjectLayer);
        public static readonly int LaborLayerId = SortingLayer.NameToID(LaborLayer);
        public static readonly int WeatherLayerId = SortingLayer.NameToID(WeatherLayer);
        public static readonly int UILayerId = SortingLayer.NameToID(UILayer);
    }
}