using System;
using UnityEngine;
using Hydrosphere.Calendar;

namespace Hydrosphere.Weather.Rain
{
    public class RainManager : MonoBehaviour
    {
        private const string k_StartRainMenu = "Start Rain";
        private const string k_StopRainMenu = "Stop Rain";

        private const float k_MinutesPerHour = 60f;

        // Rain steps once per game minute from TimeManager.
        private const float k_MinutesPerStep = 1f;

        public static RainManager Instance { get; private set; }

        [Header("Humidity band")]
        [Range(0f, 1f)]
        [SerializeField] private float _rainStartHumidity = 0.9f;

        [Range(0f, 1f)]
        [SerializeField] private float _rainStopHumidity = 0.25f;

        [Header("Rain")]
        [SerializeField] private float _minIntensity = 10f;
        [SerializeField] private float _maxIntensity = 50f;

        [Tooltip("Rain lighter than this is skipped rather than started.")]
        [SerializeField] private float _minimumRainDepthMillimeters = 0.5f;

        private bool _hasStarted = false;

        private Rainfall _currentRainfall;

        public event Action<Rainfall> RainStarted;
        public event Action<Rainfall> RainStopped;

        public Rainfall CurrentRainfall => _currentRainfall;
        public bool IsRaining => _currentRainfall != null;
        public float CurrentIntensity => IsRaining ? _currentRainfall.Intensity : 0f;

        public float RainStartHumidity => _rainStartHumidity;

        // Rain that has landed but has not been split into infiltration and runoff.
        public float UnroutedWaterVolume { get; private set; }

        public float TotalRainfallDepth { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Re-subscribe time manager when enable
        private void OnEnable()
        {
            if (_hasStarted)
            {
                SubscribeToTime();
            }
        }

        // First attempt subscribe time manager
        private void Start()
        {
            _hasStarted = true;
            SubscribeToTime();
        }

        private void OnDisable()
        {
            UnsubscribeFromTime();
        }

        // Subscribe time manager method
        private void SubscribeToTime()
        {
            if (TimeManager.Instance == null)
            {
                Debug.LogWarning("[RainManager] No TimeManager in scene, rain will not run.", this);
                return;
            }

            TimeManager.Instance.OnMinuteChanged -= HandleMinuteChanged;
            TimeManager.Instance.OnMinuteChanged += HandleMinuteChanged;
        }

        private void UnsubscribeFromTime()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnMinuteChanged -= HandleMinuteChanged;
            }
        }

        private void HandleMinuteChanged()
        {
            if (IsRaining)
            {
                UpdateRain(k_MinutesPerStep);
            }
            else
            {
                TryStartRain();
            }
        }

        private void TryStartRain()
        {
            if (WeatherManager.Instance == null)
            {
                return;
            }

            if (WeatherManager.Instance.RelativeHumidity >= _rainStartHumidity)
            {
                StartRain();
            }
        }

        // Rain strength in mm per hour, each rain picks a value between min and max
        public void SetIntensityRange(float min, float max)
        {
            if (min < 0f || max <= 0f || max < min)
            {
                Debug.LogError($"[RainManager] Invalid rain intensity {min} - {max}, keeping {_minIntensity} - {_maxIntensity}", this);
                return;
            }

            _minIntensity = min;
            _maxIntensity = max;
        }

        [ContextMenu(k_StartRainMenu)]
        public void StartRain()
        {
            if (IsRaining || WeatherManager.Instance == null)
            {
                return;
            }

            float depth = CalculateRainDepth();
            if (depth < _minimumRainDepthMillimeters)
            {
                return;
            }

            float intensity = UnityEngine.Random.Range(_minIntensity, _maxIntensity);
            float durationMinutes = depth / intensity * k_MinutesPerHour;

            _currentRainfall = new Rainfall(intensity, durationMinutes);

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

            RainStopped?.Invoke(finishedRainfall);
        }

        // For check, if water is enough to fall
        private float CalculateRainDepth()
        {
            WeatherManager weather = WeatherManager.Instance;

            float stopVolume = _rainStopHumidity * weather.MaxAirCapacity;
            float rainableVolume = weather.AirMoisture - stopVolume;

            return rainableVolume > 0f ? weather.VolumeToDepth(rainableVolume) : 0f;
        }

        private void UpdateRain(float minutes)
        {
            float addedDepth = _currentRainfall.Advance(minutes);

            if (addedDepth > 0f)
            {
                float requestedVolume = WeatherManager.Instance.DepthToVolume(addedDepth);
                float suppliedVolume = WeatherManager.Instance.ConsumeAirMoisture(requestedVolume);
                float suppliedDepth = WeatherManager.Instance.VolumeToDepth(suppliedVolume);

                TotalRainfallDepth += suppliedDepth;

                float acceptedVolume = WeatherManager.Instance.RainOntoAllWaterCells(suppliedDepth);
                UnroutedWaterVolume += Mathf.Max(0f, suppliedVolume - acceptedVolume);

                if (suppliedVolume < requestedVolume)
                {
                    _currentRainfall.CutShort();
                }
            }

            if (_currentRainfall.IsFinished)
            {
                StopRain();
            }
        }
    }
}