using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Weather.Rain
{
    // Rain Status panel for InspectMode.
    public class RainInspectPanel : IInspectPanel
    {
        private const int k_LineCount = 4;

        public bool IsAvailable => RainManager.Instance != null;
        public int LineCount => k_LineCount;

        public void Draw(Rect area)
        {
            RainManager rain = RainManager.Instance;
            WeatherManager weather = WeatherManager.Instance;

            GUI.Box(area, "");
            GUILayout.BeginArea(area);
            GUILayout.Label("  <b>Rain</b>");

            if (rain.IsRaining)
            {
                Rainfall rainfall = rain.CurrentRainfall;
                GUILayout.Label($"  Raining: {rainfall.Intensity:0.0} mm/hr, {rainfall.Depth:0.0} / {rainfall.TotalDepth:0.0} mm");
            }
            else if (weather != null)
            {
                GUILayout.Label($"  Dry: RH {weather.RelativeHumidity * 100f:0.0}% of {rain.RainStartHumidity * 100f:0.0}% needed");
            }
            else
            {
                GUILayout.Label("  Dry");
            }

            GUILayout.Label($"  Rainfall total: {rain.TotalRainfallDepth:0.0} mm");
            GUILayout.Label($"  Unrouted (on ground): {rain.UnroutedWaterVolume:0.00} m3");
            GUILayout.EndArea();
        }
    }
}
