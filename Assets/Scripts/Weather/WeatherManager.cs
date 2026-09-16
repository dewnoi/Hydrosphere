using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Water;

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
     */
    public class WeatherManager : MonoBehaviour
    {
        // I decide to add Tooltip to Inspector since this might cause confusion.
        public static WeatherManager Instance { get; private set; }

        [SerializeField] private float _temperatureCelsius = 25f;

        [Header("Evaporation : Dalton's Law: E = k * (e_s - e_a)")]
        [Tooltip("Mass-transfer coefficient 'k'. Real Dalton's Law calculate this from wind " +
                 "speed, which we does not implement it yet, so we use _massTransferCoefficient, " +
                 "tune it during until evaporation feels right.")]
        [SerializeField] private float _massTransferCoefficient = 0.02f;

        [Tooltip("In current state we assumed volume (m^3) of air cover the whole map, used to " +
                 "turn AirMoisture into a relative humidity for the e_a calculation. There is " +
                 "no 'atmosphere size' for a small map, this is " +
                 "stand in for that.")]
        [SerializeField] private float _maxAirCapacity = 1000f;

        [Header("Timing")]
        [Tooltip("How many simulated hours pass per evaporation tick. Dalton's Law gives a " +
                 "per/day rate, so this is converted to a fraction of a day as we discuss last meeting.")]
        [SerializeField] private float _simulatedHoursPerTick = 24f;

        [Tooltip("How many real-world seconds one tick takes.")]
        [SerializeField] private float _realSecondsPerTick = 120f;

        /* One WaterCell tile represents a 3m x 3m x 3m block, a 3m x 3m footprint or surface, up to
         * 3m deep. WaterCell's 0-1 "amount" is the fraction of that 3m depth currently filled.
         */
        private const float k_TileFootprintAreaSquareMeters = 3f * 3f;
        private const float k_TileMaxDepthMeters = 3f;

        private const float k_HoursPerDay = 24f;

        // How much water (m^3) is currently suspended in the air, map-wide. initialy 0.
        private float _airMoisture = 0f;

        private Coroutine _evaporationRoutine;

        public float AirMoisture => _airMoisture;
        public float Temperature => _temperatureCelsius;
        public float MaxAirCapacity => _maxAirCapacity;

        // depth (m) evaporated on the most recent tick. for observation.
        public float LastEvaporationDepthMeters { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _evaporationRoutine = StartCoroutine(EvaporationLoop());
        }

        private IEnumerator EvaporationLoop()
        {
            WaitForSeconds wait = new WaitForSeconds(_realSecondsPerTick);

            while (true)
            {
                yield return wait;
                RunEvaporationTick();
            }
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
            float saturationVaporPressure = CalculateSaturationVaporPressure(_temperatureCelsius);
            // e_a
            float actualVaporPressure = CalculateActualVaporPressure(saturationVaporPressure);
            // E
            float evaporationDepthPerDay = _massTransferCoefficient * (saturationVaporPressure - actualVaporPressure);

            float simulatedDaysThisTick = _simulatedHoursPerTick / k_HoursPerDay;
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
            float relativeHumidity = Mathf.Clamp01(_airMoisture / _maxAirCapacity);
            return relativeHumidity * saturationVaporPressure;
        }

        private void EvaporateFromAllWaterCells(float evaporationDepthMeters)
        {
            /* Moisture in air is already full, return
             * since if not we end up need to convert the excessive moisture into water and put in back anyway.
             * which might cause trouble
             */
            float airMoistureHeadroom = _maxAirCapacity - _airMoisture;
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
                WaterManager.Instance.ApplyEvaporation(entry.Key, scaledAmountLost);
                totalVolumeEvaporated += scaledAmountLost * k_TileMaxDepthMeters * k_TileFootprintAreaSquareMeters;
            }

            _airMoisture += totalVolumeEvaporated;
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
