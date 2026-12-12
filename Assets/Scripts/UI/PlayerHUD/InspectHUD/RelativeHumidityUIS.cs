using Hydrosphere.UI;

namespace Hydrosphere.Weather
{
    public class RelativeHumidityUIS : HudLabelUIS
    {
        private const string k_LabelName = "RelativeHumidityLabel";
        private const string k_NoValue = "Relative Humidity: --";
        private const float k_PercentScale = 100f;

        protected override string LabelName => k_LabelName;

        protected override string GetText()
        {
            WeatherManager weather = WeatherManager.Instance;
            if (weather == null) return k_NoValue;

            return $"Relative Humidity: {weather.RelativeHumidity * k_PercentScale:0}%";
        }
    }
}