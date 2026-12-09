using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Levels
{
    // Builds a level from an empty scene: picks the level, spawns its map, then every system prefab.
    // Runs before everything else so the spawned systems wake up in a ready scene.
    [DefaultExecutionOrder(-1000)]
    public class LevelBootstrapper : MonoBehaviour
    {
        // Used when Play is pressed in this scene without picking a level first
        [SerializeField] private LevelData _defaultLevel;

        // Spawned in list order. Tile Systems must be first, other systems look for GridManager when they wake up
        [SerializeField] private List<GameObject> _systemPrefabs = new List<GameObject>();

        private void Awake()
        {
            LevelData level = LevelSession.Current != null ? LevelSession.Current : _defaultLevel;
            if (level == null)
            {
                Debug.LogError("[LevelBootstrapper] No level selected and no default level set", this);
                return;
            }

            // Other systems (e.g. WinningManager) read the level from here
            LevelSession.Select(level);

            SpawnMap(level);
            SpawnSystems();
        }

        private void SpawnMap(LevelData level)
        {
            if (level.MapPrefab == null)
            {
                Debug.LogError($"[LevelBootstrapper] '{level.DisplayName}' has no map prefab", this);
                return;
            }

            Spawn(level.MapPrefab);
        }

        private void SpawnSystems()
        {
            foreach (GameObject prefab in _systemPrefabs)
            {
                if (prefab == null) continue;

                // A bootstrapper in its own list would spawn itself forever
                if (prefab.GetComponentInChildren<LevelBootstrapper>(true) != null)
                {
                    Debug.LogError($"[LevelBootstrapper] '{prefab.name}' has a LevelBootstrapper, skipped", this);
                    continue;
                }

                Spawn(prefab);
            }
        }

        // Keep the prefab name so the Hierarchy reads like a hand-made scene
        private static void Spawn(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab);
            instance.name = prefab.name;
        }
    }
}
