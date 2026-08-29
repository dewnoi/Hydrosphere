using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Spawn Labor for testing
    public class LaborSpawner : MonoBehaviour
    {
        private const string SPAWNED_OBJECT_PREFIX = "Labor_";

        // Remove when meter have real source
        private const float MIN_RANDOM_METER = 0.35f;

        // Inspector bar and declare init value
        [Header("Spawn Settings")]
        [SerializeField] private Labor laborPrefab;
        [SerializeField] private int spawnCount = 12;
        [SerializeField] private Vector2 spawnAreaSize = new Vector2(10f, 6f);
        [SerializeField] private bool spawnOnStart = true;

        [Header("Variation")]
        [Tooltip("Random the meter value so hover panel show different number")]
        [SerializeField] private bool randomizeMeters = true;

        // Keep what we spawn so we can clear all at once
        private readonly List<Labor> spawnedLabors = new List<Labor>();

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
                Labor labor = createLabor(i);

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

                destroySafely(spawnedLabors[i].gameObject);
            }

            spawnedLabors.Clear();
        }

        // Make one labor and feed it the species data
        private Labor createLabor(int index)
        {
            LaborSpecies species = LaborCatalog.GetRandomSpecies();
            LaborStats stats = LaborCatalog.Get(species);

            if (stats == null)
            {
                return null;
            }

            Vector2 position = getRandomPositionInArea();

            // Use prefab when there is one, else build the object here
            Labor labor;

            if (laborPrefab != null)
            {
                labor = Instantiate(laborPrefab, position, Quaternion.identity, transform);
            }
            else
            {
                labor = createLaborFromScratch(position);
            }

            labor.gameObject.name = SPAWNED_OBJECT_PREFIX + index + "_" + stats.DisplayName;
            labor.Initialize(stats);

            if (randomizeMeters)
            {
                labor.SetHappiness(getRandomMeter());
                labor.SetFood(getRandomMeter());
                labor.SetEnvironment(getRandomMeter());
            }

            return labor;
        }

        private Labor createLaborFromScratch(Vector2 position)
        {
            GameObject laborObject = new GameObject(SPAWNED_OBJECT_PREFIX);
            laborObject.transform.SetParent(transform);
            laborObject.transform.position = position;

            return laborObject.AddComponent<Labor>();
        }

        // Random point iaround the spawner
        private Vector2 getRandomPositionInArea()
        {
            float halfWidth = spawnAreaSize.x * 0.5f;
            float halfHeight = spawnAreaSize.y * 0.5f;

            float x = Random.Range(-halfWidth, halfWidth);
            float y = Random.Range(-halfHeight, halfHeight);

            return (Vector2)transform.position + new Vector2(x, y);
        }

        private float getRandomMeter()
        {
            return Random.Range(MIN_RANDOM_METER, Labor.METER_MAX);
        }

        // Destroy work only in play mode, DestroyImmediate only in editor
        private void destroySafely(GameObject target)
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