using Hydrosphere.UI;

namespace Hydrosphere.Weather
{
    public class TemperatureUIS : HudLabelUIS
    {
        private const string k_LabelName = "TemperatureLabel";
        private const string k_NoValue = "Temperature: --";

        protected override string LabelName => k_LabelName;

        protected override string GetText()
        {
            WeatherManager weather = WeatherManager.Instance;
            if (weather == null) return k_NoValue;

            return $"Temperature: {weather.Temperature:0.#}°C";
        }
    }
}