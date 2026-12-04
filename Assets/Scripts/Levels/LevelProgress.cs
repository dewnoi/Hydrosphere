using UnityEngine;

namespace Hydrosphere.Levels
{
    // Saved level progress
    public static class LevelProgress
    {
        private const string k_ClearKeyPrefix = "LevelClear_";

        public static bool IsCleared(LevelData level)
            => level != null && PlayerPrefs.GetInt(ClearKey(level), 0) == 1;

        public static void MarkCleared(LevelData level)
        {
            if (level == null) return;

            PlayerPrefs.SetInt(ClearKey(level), 1);
            PlayerPrefs.Save();
        }

        // Id is the save key, asset name only as a fallback
        private static string ClearKey(LevelData level)
        {
            if (string.IsNullOrEmpty(level.Id))
            {
                Debug.LogWarning($"[LevelProgress]: {level.name} has no Id, saving by asset name");
                return k_ClearKeyPrefix + level.name;
            }
            return k_ClearKeyPrefix + level.Id;
        }

        // For debug during dev
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Hydrosphere/Reset Level Progress")]
        private static void ResetAll()
        {
            // Only our keys, other PlayerPrefs (settings) stay
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:LevelData"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                LevelData level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (level != null) PlayerPrefs.DeleteKey(ClearKey(level));
            }

            PlayerPrefs.Save();
            Debug.Log("[LevelProgress]: Level progress reset");
        }
#endif
    }
}
