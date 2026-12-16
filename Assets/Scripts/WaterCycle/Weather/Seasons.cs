using System.Collections.Generic;

namespace Hydrosphere.Weather
{
    public enum Season
    {
        None = 0,
        Spring = 1,
        Summer = 2,
        Rain = 3,
        Winter = 4,
    }

    public static class Seasons
    {
        private static readonly Dictionary<Season, float> k_AverageTemperature = new Dictionary<Season, float>
        {
            { Season.Winter, 27f },   
            { Season.Summer, 33f },    
            { Season.Rain, 29f },
            { Season.Spring, 31f }, // Not sure if it follow real world
        };

        private const int k_SeasonCount = 4;

        public static Season GetSeason(int month)
        {
            int index = ((month % k_SeasonCount) + k_SeasonCount) % k_SeasonCount;
            return (Season)(index + 1); // +1 to skip None
        }

        public static bool TryGetAverageTemperature(Season season, out float temperature)
        {
            return k_AverageTemperature.TryGetValue(season, out temperature);
        }
    }
}