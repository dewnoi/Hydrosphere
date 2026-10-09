using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Weather
{
    // Weather Status panel for InspectMode.
    public class WeatherInspectPanel : IInspectPanel
    {
        private const int k_LineCount = 6;

        public bool IsAvailable => WeatherManager.Instance != null;
        public int LineCount => k_LineCount;

        public void Draw(Rect area)
        {
            WeatherManager weather = WeatherManager.Instance;

            GUI.Box(area, "");
            GUILayout.BeginArea(area);
            GUILayout.Label("  <b>Weather</b>");
            GUILayout.Label($"  Season: {weather.Season} ({weather.Temperature:0.0} C)");
            GUILayout.Label($"  Map area: {weather.MapArea:0} m2");
            GUILayout.Label($"  Air capacity: {weather.MaxAirCapacity:0.0} m3");
            GUILayout.Label($"  Air moisture: {weather.AirMoisture:0.00} m3 ({weather.RelativeHumidity * 100f:0.0}% RH)");
            GUILayout.Label($"  Last tick evaporated: {weather.LastEvaporationDepthMeters * 1000f:0.00} mm depth");
            GUILayout.EndArea();
        }
    }
}
