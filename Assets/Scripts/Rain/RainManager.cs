using System;
using UnityEngine;

namespace Hydrosphere.Weather
{
    public class RainManager : MonoBehaviour
    {
        private const string k_StartRainMenu = "Start Rain";
        private const string k_StopRainMenu = "Stop Rain";

        public static RainManager Instance { get; private set; }

        [Header("Time")]
        // Temporary until the main gameclock
        [SerializeField] private float k_GameMinutesPerSecond = 10f;

        private Rainfall _currentRainfall;
        private float _dryMinutesRemaining;

        public event Action<Rainfall> RainStarted;
        public event Action<Rainfall> RainStopped;

        public Rainfall CurrentRainfall => _currentRainfall;
        public bool IsRaining => _currentRainfall != null;
        public float CurrentIntensity => IsRaining ? _currentRainfall.Intensity : 0f;

        public float TotalRainfallDepth { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ResetDryTimer();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            float minutes = Time.deltaTime * k_GameMinutesPerSecond;

            if (IsRaining)
            {
                UpdateRain(minutes);
            }
            else
            {
                UpdateDry(minutes);
            }
        }

        [ContextMenu(k_StartRainMenu)]
        public void StartRain()
        {
            if (IsRaining)
            {
                return;
            }

            float intensity = 15f;
            float duration = 180f;
            _currentRainfall = new Rainfall(intensity, duration);

            RainStarted?.Invoke(_currentRainfall);
        }

        [ContextMenu(k_StopRainMenu)]
        public void StopRain()
        {
            if (!IsRaining)
            {
                return;
            }

            Rainfall finishedRainfall = _currentRainfall;
            _currentRainfall = null;
            ResetDryTimer();

            RainStopped?.Invoke(finishedRainfall);
        }

        private void UpdateRain(float minutes)
        {
            TotalRainfallDepth += _currentRainfall.Advance(minutes);

            if (_currentRainfall.IsFinished)
            {
                StopRain();
            }
        }

        private void UpdateDry(float minutes)
        {
            _dryMinutesRemaining -= minutes;

            if (_dryMinutesRemaining <= 0f)
            {
                StartRain();
            }
        }

        private void ResetDryTimer()
        {
            _dryMinutesRemaining = 720f;
        }
    }
}