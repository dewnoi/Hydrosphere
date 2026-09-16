using UnityEngine;

namespace Hydrosphere.Weather
{
    // Always-on debug panel for WeatherManager, place holder until merging with branch that InspectMode exist.
    public class WeatherDebugHUD : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            new GameObject("WeatherDebugHUD").AddComponent<WeatherDebugHUD>();
        }

        private void OnGUI()
        {
            if (WeatherManager.Instance == null) return;

            WeatherManager weather = WeatherManager.Instance;

            float relativeHumidityPercent = weather.MaxAirCapacity > 0f
                ? Mathf.Clamp01(weather.AirMoisture / weather.MaxAirCapacity) * 100f
                : 0f;

            float waterInCells = weather.CalculateTotalCellWaterVolume();
            float totalWaterInSystem = waterInCells + weather.AirMoisture;

            const float width = 260f;
            const float height = 160f;
            Rect panelRect = new Rect(10f, 10f, width, height);

            GUI.Box(panelRect, "");
            GUILayout.BeginArea(panelRect);
            GUILayout.Label("  <b>Weather Debug</b>");
            GUILayout.Label($"  Temperature: {weather.Temperature:0.0} C");
            GUILayout.Label($"  Air Moisture: {weather.AirMoisture:0.00} m3 ({relativeHumidityPercent:0.0}% RH)");
            GUILayout.Label($"  Last tick evaporated: {weather.LastEvaporationDepthMeters * 1000f:0.00} mm depth");
            GUILayout.Label($"  Water still in cells: {waterInCells:0.00} m3");
            GUILayout.Label($"  Total water (should stay constant): {totalWaterInSystem:0.00} m3");
            GUILayout.EndArea();
        }
    }
}
