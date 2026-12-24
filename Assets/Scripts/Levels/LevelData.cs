using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Dialogue;
using Hydrosphere.UI;
using Hydrosphere.Calendar; 
using Hydrosphere.Weather;
using Hydrosphere.Structures;
using Hydrosphere.Labor;
using Hydrosphere.Utility;

namespace Hydrosphere.Levels
{
    [CreateAssetMenu(fileName = "NewLevelData", menuName = "Hydrosphere/Level Data")]
    public class LevelData : ScriptableObject
    {
        public string Id;
        public string DisplayName;

        // scene name in Build Settings.
        public string SceneName;

        // Optional, the image is hidden when empty.
        public Sprite Thumbnail;

        // Hand-made map for this level, spawned by LevelBootstrapper. World generation will replace this later
        public GameObject MapPrefab;

        // Played when the level starts, the tutorial opens after it ends. Both optional
        public DialogueData Dialogue;
        public TutorialData TutorialAfterDialogue;

        // Same as the date shown on the HUD, e.g. Summer - 01
        [Header("Start Time")]
        public Season StartSeason = Season.Spring;
        [Range(1, TimeManager.k_DayInMonth)] public int StartDayOfSeason = 1;
        [Range(0, TimeManager.k_HourInDay - 1)] public int StartHour = 0;
        [Range(0, TimeManager.k_MinuteInHour - 1)] public int StartMinute = 0;

        [Header("Start Weather")]
        // Share of the most moisture the air can hold, 0 = dry, 1 = full
        [Range(0f, 1f)] public float StartAirHumidity = 0f;

        // Each rain picks its strength (mm per hour) between these
        [Min(0f)] public float MinRainIntensity = 10f;
        [Min(0f)] public float MaxRainIntensity = 50f;

        // Water already inside every ground block, as a share of what that soil can hold. Wetter soil floods sooner
        [Header("Start Ground")]
        public SoilMoistureLevel StartSoilMoisture = SoilMoistureLevel.Dry;

        // Structures the map starts with (trees, stones, labor houses). Placed on random free cells for now
        [Header("Start Structures")]
        public List<StructureSpawn> StartStructures = new List<StructureSpawn>();

        // Species, count and Wild/Labor. The two counts below are only used when this is empty
        [Header("Start Labor")]
        public LaborSpawnPreset LaborPreset;

        // Random species. Starting Labor count is how many of them start as Labor, the rest are Wild
        [Min(0)] public int LaborSpawnCount = 2;
        [Min(0)] public int StartingLaborCount = 0;

        // What the player can build, in menu order. Empty = everything
        [Header("Player Options")]
        public StructureSetPreset StructureSet;

        // Modes the player cannot enter in this level. Empty = all allowed
        public List<GameMode> DisabledModes = new List<GameMode>();

        // Day count for TimeManager. Each season is one month, starting from Spring
        public int StartDay
        {
            get
            {
                int seasonIndex = Mathf.Max(0, (int)StartSeason - (int)Season.Spring);
                return seasonIndex * TimeManager.k_DayInMonth + StartDayOfSeason - 1;
            }
        }

        // Difficulty and winning condition data 
        [Min(1)] public int DayRequired = 1;

        public List<WinCondition> Conditions = new List<WinCondition>();
        
    }
}
