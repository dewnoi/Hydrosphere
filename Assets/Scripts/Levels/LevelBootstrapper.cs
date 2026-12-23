using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Dialogue;
using Hydrosphere.GridSystem;
using Hydrosphere.Calendar;
using Hydrosphere.Weather;
using Hydrosphere.Weather.Rain;
using Hydrosphere.Infiltration;
using Hydrosphere.Structures;
using Hydrosphere.Labor;
using Hydrosphere.UI;
using Hydrosphere.Controller;
using Hydrosphere.Utility;

namespace Hydrosphere.Levels
{
    // Builds a level from an empty scene: picks the level, spawns its map, then every system prefab.
    // Runs before everything else so the spawned systems wake up in a ready scene.
    [DefaultExecutionOrder(-1000)]
    public class LevelBootstrapper : MonoBehaviour
    {
        // Used when Play is pressed in this scene without picking a level first
        [SerializeField] private LevelData _defaultLevel;

        // Always spawned before the other systems, they look for GridManager when they wake up
        [SerializeField] private GameObject _tileSystemsPrefab;

        [SerializeField] private List<GameObject> _systemPrefabs = new List<GameObject>();

        // Only spawned when the scene has no camera
        [SerializeField] private GameObject _cameraPrefab;

        private LevelData _level;

        private readonly List<GameObject> _spawned = new List<GameObject>();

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
            _level = level;

            SpawnMap(level);
            // Before the systems, they look for Camera.main in their Awake
            SpawnCamera();
            SpawnTileSystems();
            SpawnSystems();
            SetUpTime(level);
            SetUpWeather(level);
            SetUpLabor(level);
            SetUpSoilMoisture(level);
            SetUpStructures(level);
            SetUpPlayerOptions(level);
        }

        // After every Awake, so the grid is ready
        private void Start()
        {
            if (_level == null) return;

            CenterCamera();
            PlayIntro();
        }

        private void PlayIntro()
        {
            if (_level.Dialogue == null)
            {
                ShowTutorial();
                return;
            }

            if (DialogueManager.Instance == null)
            {
                WarnMissing(nameof(DialogueManager));
                ShowTutorial();
                return;
            }

            DialogueManager.Instance.Play(_level.Dialogue, ShowTutorial);
        }

        private void ShowTutorial()
        {
            if (_level.TutorialAfterDialogue == null) return;

            if (WindowManager.Instance == null)
            {
                WarnMissing(nameof(WindowManager));
                return;
            }

            WindowManager.Instance.ShowTutorial(_level.TutorialAfterDialogue);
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

        private void SpawnTileSystems()
        {
            if (_tileSystemsPrefab == null)
            {
                Debug.LogError("[LevelBootstrapper] Tile Systems prefab is not set", this);
                return;
            }

            Spawn(_tileSystemsPrefab);
        }

        private void SpawnSystems()
        {
            foreach (GameObject prefab in _systemPrefabs)
            {
                if (prefab == null) continue;

                Spawn(prefab);
            }
        }

        private void SpawnCamera()
        {
            if (Camera.main != null || _cameraPrefab == null) return;
            Spawn(_cameraPrefab);
        }

        private static void WarnMissing(string systemName) => Debug.LogWarning($"[LevelBootstrapper] {systemName} not found, its set up will be skipped");

        private static void SetUpTime(LevelData level)
        {
            TimeManager time = TimeManager.Instance;
            if (time == null)
            {
                WarnMissing(nameof(TimeManager));
                return;
            }

            time.SetTimeTo(level.StartDay, level.StartHour, level.StartMinute);
        }

        private static void SetUpWeather(LevelData level)
        {
            if (WeatherManager.Instance != null)
                WeatherManager.Instance.SetStartHumidity(level.StartAirHumidity);
            else
                WarnMissing(nameof(WeatherManager));
            
            if (RainManager.Instance != null)
                RainManager.Instance.SetIntensityRange(level.MinRainIntensity, level.MaxRainIntensity);
            else
                WarnMissing(nameof(RainManager));
        }

        private void SetUpLabor(LevelData level)
        {
            LaborPopulation population = FindInSpawned<LaborPopulation>();
            if (population != null)
            {
                population.SetPreset(level.LaborPreset);
                population.SetSpawnCounts(level.LaborSpawnCount, level.StartingLaborCount);
            }
            else
                WarnMissing(nameof(LaborPopulation));
        }

        private void SetUpPlayerOptions(LevelData level)
        {
            PlacementController placement = FindInSpawned<PlacementController>();
            if (placement != null)
                placement.SetStructureSet(level.StructureSet);
            else
                WarnMissing(nameof(PlacementController));

            GameModeManager modes = FindInSpawned<GameModeManager>();
            if (modes != null)
                modes.SetDisabledModes(level.DisabledModes);
            else
                WarnMissing(nameof(GameModeManager));
        }

        private void SetUpStructures(LevelData level)
        {
            ScenePlacer placer = FindInSpawned<ScenePlacer>();
            if (placer != null)
                placer.AddRandomSpawns(level.StartStructures);
            else
                WarnMissing(nameof(ScenePlacer));
        }

        // GridManager has loaded every ground block in its Awake
        private static void SetUpSoilMoisture(LevelData level)
        {
            if (InfiltrationManager.Instance != null)
                InfiltrationManager.Instance.SetAllGroundMoisture((int)level.StartSoilMoisture / 100f);
            else
                WarnMissing(nameof(InfiltrationManager));
        }

        private static void CenterCamera()
        {
            Camera camera = Camera.main;
            GridManager grid = GridManager.Instance;
            if (camera == null || grid == null)
            {
                WarnMissing("Camera or GridManager");
                return;
            }

            Vector3 target = grid.CellToWorld(grid.MapCenterCell);
            camera.transform.position = new Vector3(target.x, target.y, camera.transform.position.z);
        }

        // Keep the prefab name so the Hierarchy reads like a hand-made scene
        private void Spawn(GameObject prefab)
        {
            // A bootstrapper that spawns itself would never stop
            if (prefab.GetComponentInChildren<LevelBootstrapper>(true) != null)
            {
                Debug.LogError($"[LevelBootstrapper] '{prefab.name}' has a LevelBootstrapper, skipped", this);
                return;
            }

            GameObject instance = Instantiate(prefab);
            instance.name = prefab.name;
            _spawned.Add(instance);
        }

        private T FindInSpawned<T>() where T : Component
        {
            foreach (GameObject obj in _spawned)
            {
                T found = obj.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
