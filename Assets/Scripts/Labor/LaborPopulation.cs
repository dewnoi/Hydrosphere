using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Labor
{
    // Spawn LaborUnit for testing
    public class LaborPopulation : MonoBehaviour
    {
        private const string k_SpawnedObjectPrefix = "Labor_";

        // Inspector bar and declare init value
        [Header("Spawn Settings")]
        [SerializeField] private LaborUnit _prefab;
        [SerializeField] private int _spawnCount = 12;
        [SerializeField] private Vector2 _spawnAreaSize = new Vector2(0, 0);
        [SerializeField] private bool _spawnOnStart = true;
        // Number of labor start as Labor instead of Wild
        [SerializeField] [Min(0)] private int _startingLaborCount = 2;
        
        [Header("Variation")]
        [Tooltip("Random the meter value so hover panel show different number")]
        [SerializeField] private bool _randomizeMeters = true;
        [SerializeField] private int _maxSpawnTry = 20;
        [SerializeField] private float _minRandomMeter = 0.35f;

        [Header("Manager")]
        [SerializeField] private GridManager _grid;

        // Keep what we spawn so we can clear all at once
        private readonly List<LaborUnit> _spawnedUnits = new List<LaborUnit>();

        public int SpawnedCount => _spawnedUnits.Count;

        private void Start()
        {
            if (_grid == null)
            {
                _grid = FindFirstObjectByType<GridManager>();

                if (_grid == null)
                {
                    Debug.LogWarning("[LaborPopulation] no GridManager, labor can walk anywhere", this);
                }
                else
                {
                    Debug.LogWarning("[LaborPopulation] grid not linked, found one in the scene", this);
                }
            }

            if (_grid != null)
            {
                _spawnAreaSize = new Vector2(_grid.MapSizeX, _grid.MapSizeY);
            }

            if (_spawnOnStart)
            {
                SpawnAll();
            }
        }

        // Call before Start. startingLaborCount is how many start as Labor, the rest are Wild
        public void SetSpawnCounts(int spawnCount, int startingLaborCount)
        {
            if (didStart) Debug.LogWarning("[LaborPopulation] SetSpawnCounts called after Start, ignored", this);
            
            _spawnCount = Mathf.Max(0, spawnCount);
            _startingLaborCount = Mathf.Clamp(startingLaborCount, 0, _spawnCount);
        }

        // Button to spawn all
        [ContextMenu("Spawn All")]
        public void SpawnAll()
        {
            ClearAll();

            for (int i = 0; i < _spawnCount; i++)
            {
                LaborUnit labor = CreateLabor(i);

                if (labor != null)
                {
                    _spawnedUnits.Add(labor);
                }
            }
        }

        // Button to clear all
        [ContextMenu("Clear All")]
        public void ClearAll()
        {
            for (int i = 0; i < _spawnedUnits.Count; i++)
            {
                if (_spawnedUnits[i] == null)
                {
                    continue;
                }

                DestroySafely(_spawnedUnits[i].gameObject);
            }

            _spawnedUnits.Clear();
        }

        // Make one labor and feed it the species data
        private LaborUnit CreateLabor(int index)
        {
            LaborSpecies species = LaborCatalog.GetRandomSpecies();
            LaborDefinition definition = LaborCatalog.Get(species);

            if (definition == null)
            {
                return null;
            }

            Vector2 position = GetRandomPositionInArea();

            LaborUnit labor;

            if (_prefab != null)
            {
                labor = Instantiate(_prefab, position, Quaternion.identity, transform);
            }
            else
            {
                labor = CreateLaborFromScratch(position);
            }

            labor.gameObject.name = k_SpawnedObjectPrefix + index + "_" + definition.DisplayName;
            labor.Initialize(definition);
            labor.SetType(index < _startingLaborCount ? LaborType.Labor : LaborType.Wild);

            if (_randomizeMeters)
            {
                labor.SetHappiness(GetRandomMeter());
            }

            return labor;
        }

        private LaborUnit CreateLaborFromScratch(Vector2 position)
        {
            GameObject laborObject = new GameObject(k_SpawnedObjectPrefix);
            laborObject.transform.SetParent(transform);
            laborObject.transform.position = position;

            return laborObject.AddComponent<LaborUnit>();
        }

        // Random point in the area, must land on cell
        private Vector2 GetRandomPositionInArea()
        {
            float halfWidth = _spawnAreaSize.x * 0.5f;
            float halfHeight = _spawnAreaSize.y * 0.5f;
            Vector2 origin = GetSpawnCenter();

            for (int i = 0; i < _maxSpawnTry; i++)
            {
                float x = Random.Range(-halfWidth, halfWidth);
                float y = Random.Range(-halfHeight, halfHeight);
                Vector2 candidate = origin + new Vector2(x, y);

                if (_grid == null || LaborManager.Instance == null)
                {
                    return candidate;
                }

                if (LaborManager.Instance.Navigation.IsOnMap(candidate))
                {
                    return candidate;
                }
            }

            Debug.LogWarning($"[LaborPopulation] no valid cell after {_maxSpawnTry} try", this);
            return origin;
        }

        // Middle of the map, so labor lands on it wherever the map prefab is placed
        private Vector2 GetSpawnCenter()
        {
            if (_grid == null) return transform.position;

            RectInt area = _grid.MapArea;
            return _grid.CellToWorld(new Vector2Int(area.x + area.width / 2, area.y + area.height / 2));
        }

        private float GetRandomMeter()
        {
            return Random.Range(_minRandomMeter, LaborUnit.k_MeterMax);
        }

        private void DestroySafely(GameObject target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
                return;
            }

            DestroyImmediate(target);
        }
    }
}