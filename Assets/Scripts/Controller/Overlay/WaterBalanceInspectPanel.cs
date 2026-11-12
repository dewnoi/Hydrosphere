using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Infiltration;
using Hydrosphere.Weather;
using Hydrosphere.Weather.Rain;

namespace Hydrosphere.Controller
{
    /* WaterBalance Status panel for InspectMode.
     * pull from both WeatherManager and Rain Manager. So it stay in /Overlay for now.
     */
    public class WaterBalanceInspectPanel : IInspectPanel
    {
        private const int k_LineCount = 6;

        public bool IsAvailable => WeatherManager.Instance != null;
        public int LineCount => k_LineCount;

        public void Draw(Rect area)
        {
            WeatherManager weather = WeatherManager.Instance;
            RainManager rain = RainManager.Instance;

            float waterInCells = weather.CalculateTotalCellWaterVolume();
            float waterOnGround = rain != null ? rain.UnroutedWaterVolume : 0f;
            InfiltrationManager infiltration = InfiltrationManager.Instance;
            float waterInSoil = infiltration != null ? infiltration.CalculateTotalMoistureVolume() : 0f;
            float totalWaterInSystem = waterInCells + waterInSoil + weather.AirMoisture + waterOnGround;

            GUI.Box(area, "");
            GUILayout.BeginArea(area);
            GUILayout.Label("  <b>Water balance</b>");
            GUILayout.Label($"  In cells: {waterInCells:0.00} m3");
            GUILayout.Label($"  In soil: {waterInSoil:0.00} m3");
            GUILayout.Label($"  In air: {weather.AirMoisture:0.00} m3");
            GUILayout.Label($"  On ground, not routed: {waterOnGround:0.00} m3");
            GUILayout.Label($"  Total (should stay constant): {totalWaterInSystem:0.00} m3");
            GUILayout.EndArea();
        }
    }
}