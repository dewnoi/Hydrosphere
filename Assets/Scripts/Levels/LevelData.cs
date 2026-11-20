using UnityEngine;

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

        // Difficulty and winning condition data 
        public int DayRequired;
        
        public bool IsClear = false; 

        public void LevelClear(){
            IsClear = true; 
        }
    }
}
