using UnityEngine;

namespace Hydrosphere.Levels
{
    // Saves which levels are cleared, so it stays after the game closes
    public static class LevelProgress
    {
        private const string k_KeyPrefix = "LevelClear_";

        public static bool IsClear(string levelId)
            => PlayerPrefs.GetInt(k_KeyPrefix + levelId, 0) == 1;

        public static void MarkClear(string levelId)
        {
            PlayerPrefs.SetInt(k_KeyPrefix + levelId, 1);
            PlayerPrefs.Save();
        }

        public static void Reset(string levelId)
        {
            PlayerPrefs.DeleteKey(k_KeyPrefix + levelId);
            PlayerPrefs.Save();
        }
    }
}
