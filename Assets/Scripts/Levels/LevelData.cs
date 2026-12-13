using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Dialogue;
using Hydrosphere.UI;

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

        // Difficulty and winning condition data 
        [Min(1)] public int DayRequired = 1;

        public List<WinCondition> Conditions = new List<WinCondition>();
        
    }
}
