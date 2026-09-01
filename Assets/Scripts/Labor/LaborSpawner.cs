using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Spawn LaborUnit for testing
    public class LaborSpawner : MonoBehaviour
    {
        private const string SPAWNED_OBJECT_PREFIX = "Labor_";

        // Remove when meter have real source
        private const float MIN_RANDOM_METER = 0.35f;

        // Inspector bar and declare init value
        [Header("Spawn Settings")]
        [SerializeField] private LaborUnit laborPrefab;
        [SerializeField] private int spawnCount = 12;
        [SerializeField] private Vector2 spawnAreaSize = new Vector2(10f, 6f);
        [SerializeField] private bool spawnOnStart = true;

        [Header("Variation")]
        [Tooltip("Random the meter value so hover panel show different number")]
        [SerializeField] private bool randomizeMeters = true;

        // Keep what we spawn so we can clear all at once
        private readonly List<LaborUnit> spawnedLabors = new List<LaborUnit>();

        public int SpawnedCount => spawnedLabors.Count;

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnAll();
            }
        }

        // Button to spawn all
        [ContextMenu("Spawn All")]
        public void SpawnAll()
        {
            ClearAll();

            for (int i = 0; i < spawnCount; i++)
            {
                LaborUnit labor = CreateLabor(i);

                if (labor != null)
                {
                    spawnedLabors.Add(labor);
                }
            }
        }

        // Button to clear all
        [ContextMenu("Clear All")]
        public void ClearAll()
        {
            for (int i = 0; i < spawnedLabors.Count; i++)
            {
                if (spawnedLabors[i] == null)
                {
                    continue;
                }

                DestroySafely(spawnedLabors[i].gameObject);
            }

            spawnedLabors.Clear();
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

            if (laborPrefab != null)
            {
                labor = Instantiate(laborPrefab, position, Quaternion.identity, transform);
            }
            else
            {
                labor = CreateLaborFromScratch(position);
            }

            labor.gameObject.name = SPAWNED_OBJECT_PREFIX + index + "_" + definition.DisplayName;
            labor.Initialize(definition);

            if (randomizeMeters)
            {
                labor.SetHappiness(GetRandomMeter());
                labor.SetFood(GetRandomMeter());
                labor.SetEnvironment(GetRandomMeter());
            }

            return labor;
        }

        private LaborUnit CreateLaborFromScratch(Vector2 position)
        {
            GameObject laborObject = new GameObject(SPAWNED_OBJECT_PREFIX);
            laborObject.transform.SetParent(transform);
            laborObject.transform.position = position;

            return laborObject.AddComponent<LaborUnit>();
        }

        // Random point iaround the spawner
        private Vector2 GetRandomPositionInArea()
        {
            float halfWidth = spawnAreaSize.x * 0.5f;
            float halfHeight = spawnAreaSize.y * 0.5f;

            float x = Random.Range(-halfWidth, halfWidth);
            float y = Random.Range(-halfHeight, halfHeight);

            return (Vector2)transform.position + new Vector2(x, y);
        }

        private float GetRandomMeter()
        {
            return Random.Range(MIN_RANDOM_METER, LaborUnit.METER_MAX);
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