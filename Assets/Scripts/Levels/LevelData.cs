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
        
        // Read from saved progress, not stored in this asset
        public bool IsClear => LevelProgress.IsClear(Id);

        public void LevelClear() => LevelProgress.MarkClear(Id);

        [ContextMenu("Reset Clear Progress")]
        private void ResetClear() => LevelProgress.Reset(Id);
    }
}
