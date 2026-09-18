using UnityEngine;
using Hydrosphere.Weather.Rain;

namespace Hydrosphere.Weather
{
    // Always-on debug panel for WeatherManager, place holder until merging with branch that InspectMode exist.
    public class WeatherDebugHUD : MonoBehaviour
    {
        private const float k_PanelWidth = 300f;
        private const float k_PanelHeight = 360f;
        private const float k_SectionSpacing = 4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            new GameObject("WeatherDebugHUD").AddComponent<WeatherDebugHUD>();
        }

        private void OnGUI()
        {
            if (WeatherManager.Instance == null) return;

            WeatherManager weather = WeatherManager.Instance;
            RainManager rain = RainManager.Instance;

            Rect panelRect = new Rect(10f, 10f, k_PanelWidth, k_PanelHeight);

            GUI.Box(panelRect, "");
            GUILayout.BeginArea(panelRect);

            GUILayout.Label("  <b>Weather</b>");
            DrawWeather(weather);

            GUILayout.Space(k_SectionSpacing);
            GUILayout.Label("  <b>Rain</b>");
            DrawRain(rain, weather);

            GUILayout.Space(k_SectionSpacing);
            GUILayout.Label("  <b>Water balance</b>");
            DrawWaterBalance(weather, rain);

            GUILayout.EndArea();
        }

        private void DrawWeather(WeatherManager weather)
        {
            GUILayout.Label($"  Season: {weather.Season} ({weather.Temperature:0.0} C)");
            GUILayout.Label($"  Map area: {weather.MapArea:0} m2");
            GUILayout.Label($"  Air capacity: {weather.MaxAirCapacity:0.0} m3");
            GUILayout.Label($"  Air moisture: {weather.AirMoisture:0.00} m3 " +
                            $"({weather.RelativeHumidity * 100f:0.0}% RH)");
            GUILayout.Label($"  Last tick evaporated: {weather.LastEvaporationDepthMeters * 1000f:0.00} mm depth");
        }

        private void DrawRain(RainManager rain, WeatherManager weather)
        {
            if (rain == null)
            {
                GUILayout.Label("  No RainManager in scene");
                return;
            }

            if (rain.IsRaining)
            {
                Rainfall rainfall = rain.CurrentRainfall;
                GUILayout.Label($"  Raining: {rainfall.Intensity:0.0} mm/hr, " +
                                $"{rainfall.Depth:0.0} / {rainfall.TotalDepth:0.0} mm");
            }
            else
            {
                GUILayout.Label($"  Dry: RH {weather.RelativeHumidity * 100f:0.0}% " +
                                $"of {rain.RainStartHumidity * 100f:0.0}% needed");
            }

            GUILayout.Label($"  Rainfall total: {rain.TotalRainfallDepth:0.0} mm");
        }

        private void DrawWaterBalance(WeatherManager weather, RainManager rain)
        {
            float waterInCells = weather.CalculateTotalCellWaterVolume();
            float waterOnGround = rain != null ? rain.UnroutedWaterVolume : 0f;
            float totalWaterInSystem = waterInCells + weather.AirMoisture + waterOnGround;

            GUILayout.Label($"  In cells: {waterInCells:0.00} m3");
            GUILayout.Label($"  In air: {weather.AirMoisture:0.00} m3");
            GUILayout.Label($"  On ground, not routed: {waterOnGround:0.00} m3");
            GUILayout.Label($"  Total (should stay constant): {totalWaterInSystem:0.00} m3");
        }
    }
}