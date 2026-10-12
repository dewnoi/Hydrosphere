using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Water;
using Hydrosphere.GridSystem;
using Hydrosphere.Calendar;

namespace Hydrosphere.Weather
{
    /* Track a MAP-WIDE of how much water is in the air (AirMoisture), and move water out of every WaterCell over time to store it.
     * But Event such as Rain will be seperate feature which consume AirMoisture to trigger.
     *
     *
     * Reference
     *
     * - Dalton's Law of evaporation, E = k(e_s - e_a) from Lecture CVE386, Week 4, Slide 14
     *
     * - E is Evaporation rate.
     *
     * - k is Mass-transfer coefficient, which normally should be calculated using windspeed, but since we havent create dynamic one yet
     *   so i keep it simple by _massTransferCoefficient = 0.02f
     *
     * - e_s is Saturation vapor pressure, we use Magnus/Tetens reference method via CalculateSaturationVaporPressure,
     *   to turn a temperature into e_s.
     *
     * - e_a is actual vapor pressure, we treat AirMoisture/MaxAirCapacity as a relative humidity.
     *   then feedback update via e_a = relativeHumidity * e_s via CalculateActualVaporPressure.
     *   NOTE : Real e_a should come from the actual partial pressure of water vapor in the air
     *   a gas-phase quantity you'd normally derive via the ideal gas law (PV = nRT) from
     *   the mass of vapor. We don't do that here, since AirMoisture is tracked as a
     *   liquid-water volume (m^3).
     *
     *   Instead, we treat AirMoisture/MaxAirCapacity as a stand in for relative humidity
     *   (RH), then apply the standard RH-to-vapor-pressure relationship, e_a = RH * e_s.
     *   comparing a liquid volume ratio to a pressure ratio which reproduces the one behavior : as AirMoisture
     *   climbs toward MaxAirCapacity, e_a climbs toward e_s, (e_s - e_a) shrinks, and
     *   evaporation slows down in real Hydrology think it like simpliflying thing.
     *
     *   I guess Dalton does not care how e_a was produced.
     *
     * - RainManager is that separate feature. It calls ConsumeAirMoisture to take water back
     *   out of the air, which closes the cycle: evaporation fills AirMoisture, rain empties it.
     */
    public class WeatherManager : MonoBehaviour
    {
        // I decide to add Tooltip to Inspector since this might cause confusion.
        public static WeatherManager Instance { get; private set; }

        [Header("Season")]
        [Tooltip("Sets the average temperature for the time of year. None keeps >> 25 Celsius")]
        [SerializeField] private Season _season = Season.None;

        [Tooltip("Used when Season is None.")]
        [SerializeField] private float _temperatureCelsius = 25f;

        [Header("Evaporation : Dalton's Law: E = k * (e_s - e_a)")]
        [Tooltip("Mass-transfer coefficient 'k'. Real Dalton's Law calculate this from wind " +
                 "speed, which we does not implement it yet, so we use _massTransferCoefficient, " +
                 "tune it during until evaporation feels right.")]
        [SerializeField] private float _massTransferCoefficient = 0.002f;

        /* One WaterCell tile represents a 3m x 3m x 3m block, a 3m x 3m footprint or surface, up to
         * 3m deep. WaterCell's 0-1 "amount" is the fraction of that 3m depth currently filled.
         */
        private const float k_TileFootprintAreaSquareMeters = 3f * 3f;
        private const float k_TileMaxDepthMeters = 3f;

        // Used when the map area cannot be read
        private const float k_FallbackMapAreaSquareMeters = 8100f;

        private const float k_HoursPerDay = 24f;

        // Evaporation ticks once per game hour from TimeManager.
        // Dalton's Law gives a per-day rate, so each tick takes 1/24 of it.
        private const float k_SimulatedHoursPerTick = 1f;
        private const float k_MillimetersPerMeter = 1000f;
        private const float k_ReferencePrecipitableWaterMeters = 0.05f;
        private const float k_ReferenceTemperatureCelsius = 25f;

        // How much water (m^3) is currently suspended in the air, map-wide. initialy 0.
        private float _airMoisture = 0f;

        // Set in Start, so OnEnable only subscribes after every Awake has run
        private bool _hasStarted = false;

        private readonly HashSet<Vector2Int> _surfaceColumns = new HashSet<Vector2Int>();

        public float AirMoisture => _airMoisture;

        public float MapArea
        {
            get
            {
                float areaFromSurface = _surfaceColumns.Count * k_TileFootprintAreaSquareMeters;
                return areaFromSurface > 0f ? areaFromSurface : k_FallbackMapAreaSquareMeters;
            }
        }

        // Settable for season
        public Season Season
        {
            get => _season;
            set => _season = value;
        }

        public float Temperature => Seasons.TryGetAverageTemperature(_season, out float seasonTemperature)
            ? seasonTemperature
            : _temperatureCelsius;

        public float MaxAirCapacity
        {
            get
            {
                float referencePressure = CalculateSaturationVaporPressure(k_ReferenceTemperatureCelsius);
                if (referencePressure <= 0f) return 0f;

                float pressureRatio = CalculateSaturationVaporPressure(Temperature) / referencePressure;
                return k_ReferencePrecipitableWaterMeters * pressureRatio * MapArea;
            }
        }

        // Same ratio the e_a calculation uses, exposed so rain can check for saturated air.
        public float RelativeHumidity => MaxAirCapacity > 0f
            ? Mathf.Clamp01(_airMoisture / MaxAirCapacity)
            : 0f;

        // depth (m) evaporated on the most recent tick. for observation.
        public float LastEvaporationDepthMeters { get; private set; }

        private void Awake()
        {
            // Removes the duplicate component
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Re-subscribe time manager when enable
        private void OnEnable()
        {
            if (_hasStarted)
            {
                SubscribeToTime();
            }
        }

        private void OnDisable()
        {
            UnsubscribeFromTime();
        }

        // First attempt subscribe time manager
        private void Start()
        {
            if (GridManager.Instance == null)
            {
                Debug.LogWarning("[WeatherManager] No GridManager in scene.", this);
            }

            if (WaterManager.Instance == null)
            {
                Debug.LogWarning("[WeatherManager] No WaterManager in scene.", this);
            }

            RebuildSurfaceColumns();

            _hasStarted = true;
            SubscribeToTime();
        }

        // Subscribe time manager method
        private void SubscribeToTime()
        {
            if (TimeManager.Instance == null)
            {
                Debug.LogWarning("[WeatherManager] No TimeManager in scene, evaporation will not run.", this);
                return;
            }

            TimeManager.Instance.OnHourChanged -= RunEvaporationTick;
            TimeManager.Instance.OnHourChanged += RunEvaporationTick;
        }

        private void UnsubscribeFromTime()
        {
            if (TimeManager.Instance != null)
                TimeManager.Instance.OnHourChanged -= RunEvaporationTick;
        }

        // Reduce AirMoisture to be rain
        public float ConsumeAirMoisture(float requestedVolume)
        {
            if (requestedVolume <= 0f) return 0f;

            float consumed = Mathf.Min(requestedVolume, _airMoisture);
            _airMoisture -= consumed;

            return consumed;
        }

        public void RebuildSurfaceColumns()
        {
            _surfaceColumns.Clear();

            if (GridManager.Instance != null)
            {
                foreach (GridCell cell in GridManager.Instance.GetAllCells())
                {
                    _surfaceColumns.Add(ToColumn(cell.Position));
                }
            }

            if (WaterManager.Instance != null)
            {
                foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
                {
                    _surfaceColumns.Add(ToColumn(cell.GetPosition()));
                }
            }
        }

        private static Vector2Int ToColumn(Vector3Int position)
        {
            return new Vector2Int(position.x, position.y);
        }

        // Shared with rain so both sides convert between mm and m^3 the same way.
        public float DepthToVolume(float depthMillimeters)
        {
            return depthMillimeters / k_MillimetersPerMeter * MapArea;
        }

        public float VolumeToDepth(float volumeCubicMeters)
        {
            if (MapArea <= 0f) return 0f;

            return volumeCubicMeters / MapArea * k_MillimetersPerMeter;
        }

        private void RunEvaporationTick()
        {
            if (WaterManager.Instance == null) return;

            float evaporationDepthMeters = CalculateEvaporationDepthThisTick();
            LastEvaporationDepthMeters = evaporationDepthMeters;

            if (evaporationDepthMeters <= 0f) return;

            EvaporateFromAllWaterCells(evaporationDepthMeters);
        }

        // Dalton's Law E = k * (e_s - e_a)
        private float CalculateEvaporationDepthThisTick()
        {
            // e_s
            float saturationVaporPressure = CalculateSaturationVaporPressure(Temperature);
            // e_a
            float actualVaporPressure = CalculateActualVaporPressure(saturationVaporPressure);
            // E
            float evaporationDepthPerDay = _massTransferCoefficient * (saturationVaporPressure - actualVaporPressure);

            float simulatedDaysThisTick = k_SimulatedHoursPerTick / k_HoursPerDay;
            return evaporationDepthPerDay * simulatedDaysThisTick;
        }

        /* Saturation vapor pressure formula (Magnus/Tetens)
         * to turn a temperature into e_s
         * e_s = 0.6108 × exp(17.27T / (T + 237.3))
         */
        private float CalculateSaturationVaporPressure(float temperatureCelsius)
        {
            return 0.6108f * Mathf.Exp((17.27f * temperatureCelsius) / (temperatureCelsius + 237.3f));
        }

        /* Our own simpliflied way to find e_a, creates the feedback loop where evaporation slows as the air saturates.
         */
        private float CalculateActualVaporPressure(float saturationVaporPressure)
        {
            return RelativeHumidity * saturationVaporPressure;
        }

        private void EvaporateFromAllWaterCells(float evaporationDepthMeters)
        {
            /* Moisture in air is already full, return
             * since if not we end up need to convert the excessive moisture into water and put in back anyway.
             * which might cause trouble
             */
            float airMoistureHeadroom = MaxAirCapacity - _airMoisture;
            if (airMoistureHeadroom <= 0f) return;

            // Copy data from dictionary first, since C# doesnot allow to edit dic while enumeration.
            List<Vector3Int> positions = new List<Vector3Int>();
            foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
                positions.Add(cell.GetPosition());

            // Scale it back to 0-1
            float amountLostPerFullCell = evaporationDepthMeters / k_TileMaxDepthMeters;

            // 1 : working on how much each cell will lose, and what that adds up to, without touching any WaterCell yet.
            Dictionary<Vector3Int, float> amountLostByCell = new Dictionary<Vector3Int, float>();
            float uncappedTotalVolume = 0f;

            foreach (Vector3Int position in positions)
            {
                WaterCell cell = WaterManager.Instance.GetWaterCell(position);
                if (cell == null) continue;

                // Never evaporate more than the cell actually has.
                float amountLost = Mathf.Min(amountLostPerFullCell, cell.GetWaterAmount());
                if (amountLost <= 0f) continue;

                amountLostByCell[position] = amountLost;
                uncappedTotalVolume += amountLost * k_TileMaxDepthMeters * k_TileFootprintAreaSquareMeters;
            }

            // 2 : If total will over AirMoisture, we have to scale everyone down together.
            float scale = uncappedTotalVolume > airMoistureHeadroom ? airMoistureHeadroom / uncappedTotalVolume : 1f;

            float totalVolumeEvaporated = 0f;

            foreach (KeyValuePair<Vector3Int, float> entry in amountLostByCell)
            {
                float scaledAmountLost = entry.Value * scale;
                float removedAmount = WaterManager.Instance.ApplyEvaporation(entry.Key, scaledAmountLost);
                totalVolumeEvaporated += removedAmount * k_TileMaxDepthMeters * k_TileFootprintAreaSquareMeters;
            }

            _airMoisture += totalVolumeEvaporated;
        }

        /* Noted:
        *
        * - No new water cells are created. Rain never turns a dry tile into water
        *
        * - Rain landing on land is not routed. It is held in RainManager. Splitting it
        *   into initial abstraction, infiltration and runoff is the next piece of work.
        *
        */
        public float RainOntoAllWaterCells(float depthMillimeters)
        {
            if (WaterManager.Instance == null || depthMillimeters <= 0f) return 0f;

            float amountGained = depthMillimeters / k_MillimetersPerMeter / k_TileMaxDepthMeters;

            float acceptedVolume = 0f;

            foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
            {
                float accepted = WaterManager.Instance.ApplyRainfall(cell.GetPosition(), amountGained);
                acceptedVolume += accepted * k_TileMaxDepthMeters * k_TileFootprintAreaSquareMeters;
            }

            return acceptedVolume;
        }

        /* Sums every WaterCell's amount, converted to real volume (m^3), using the same
         * tile-size constants evaporation. for observation
         */
        public float CalculateTotalCellWaterVolume()
        {
            if (WaterManager.Instance == null) return 0f;

            float total = 0f;
            foreach (WaterCell cell in WaterManager.Instance.AllWaterCells)
                total += cell.GetWaterAmount() * k_TileMaxDepthMeters * k_TileFootprintAreaSquareMeters;

            return total;
        }
    }
}