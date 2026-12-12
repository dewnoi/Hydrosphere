using Hydrosphere.Calendar;
using Hydrosphere.Weather;

namespace Hydrosphere.UI
{
    // Date-month under the clock.
    public class TimeDateUIS : HudLabelUIS
    {
        private const string k_LabelName = "DateText";

        protected override string LabelName => k_LabelName;

        protected override string GetText()
        {
            int day = TimeManager.Day % TimeManager.k_DayInMonth + 1;
            Season season = WeatherManager.Instance != null ? WeatherManager.Instance.Season : Season.None;

            return $"{season} - {day:00}";
        }
    }
}