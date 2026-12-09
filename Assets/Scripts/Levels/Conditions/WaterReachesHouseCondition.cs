using Hydrosphere.Structures;
using UnityEngine;

namespace Hydrosphere.Levels
{
    // For Level 1
    [CreateAssetMenu(fileName = "WaterReachesHouseCondition", menuName = "Hydrosphere/Win Conditions/Water Reaches House")]
    public class WaterReachesHouseCondition : WinCondition
    {
        [SerializeField] private bool _requireAllHouses = false;

        [SerializeField] [Min(0f)] private float _minWaterAmount = 0f;

        protected override bool IsMet()
        {
            int occupied = 0;
            int reached = 0;

            HouseStructure[] houses = FindObjectsByType<HouseStructure>(FindObjectsSortMode.None);
            foreach (HouseStructure house in houses)
            {
                // empty houses have no labor to serve
                if (!house.IsPlaced || house.OccupantCount == 0) continue;

                occupied++;
                if (house.CanReachWater(_minWaterAmount)) reached++;
            }

            if (occupied == 0) return false;
            return _requireAllHouses ? reached == occupied : reached > 0;
        }
    }
}
