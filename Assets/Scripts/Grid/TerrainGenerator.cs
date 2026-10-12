using UnityEngine;

namespace Hydrosphere.GridSystem
{
    public class TerrainGenerator : MonoBehaviour
    {
        public float NoiseScale = 0.1f;
        public float HeightAmplitude = 5f;

        [Header("Octaves")]
        [SerializeField, Range(1, 8)] private int _octaves = 4;
        [SerializeField, Range(0f, 1f)] private float _persistence = 0.5f;
        [SerializeField, Min(1f)] private float _lacunarity = 2f;

        [Header("seed")]
        [SerializeField] private int _seed = 0;
        [SerializeField] private bool _randomizeSeed = true;

        private Vector2[] _octaveOffsets;
        public int Seed => _seed;

        public void Initialize()
        {
            if (_randomizeSeed)
            {
                _seed = Random.Range(int.MinValue, int.MaxValue);
            }

            var rng = new System.Random(_seed);
            _octaveOffsets = new Vector2[_octaves];
            for (int i = 0; i < _octaves; i++)
            {
                _octaveOffsets[i] = new Vector2(rng.Next(-10000, 10000), rng.Next(-10000, 10000));
            }
        }

        public float GetHeightAtPosition(float x, float z)
        {
            //call initialize or edit number octaves in inspector while playing
            if (_octaveOffsets == null || _octaveOffsets.Length != _octaves)
                Initialize();

            float amplitude = 1f;
            float frequency = 1f;
            float total = 0f;
            float maxValue = 0f;

            for (int i = 0; i < _octaves; i++)
            {
                float sampleX = x * NoiseScale * frequency + _octaveOffsets[i].x;
                float sampleZ = z * NoiseScale * frequency + _octaveOffsets[i].y;

                total += Mathf.PerlinNoise(sampleX, sampleZ) * amplitude;
                maxValue += amplitude;

                amplitude *= _persistence;
                frequency *= _lacunarity;
            }

            float normalized = total / maxValue;
            return normalized * HeightAmplitude;
        }
    }
}
