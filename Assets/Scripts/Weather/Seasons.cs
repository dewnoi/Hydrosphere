using System.Collections.Generic;

namespace Hydrosphere.Weather
{
    public enum Season
    {
        None = 0,
        Winter = 1,
        Summer = 2,
        Rainy = 3
    }

    public static class Seasons
    {
        private static readonly Dictionary<Season, float> k_AverageTemperature = new Dictionary<Season, float>
        {
            { Season.Winter, 27f },   
            { Season.Summer, 30f },    
            { Season.Rainy, 29f }   
        };

        public static bool TryGetAverageTemperature(Season season, out float temperature)
        {
            return k_AverageTemperature.TryGetValue(season, out temperature);
        }
    }
}