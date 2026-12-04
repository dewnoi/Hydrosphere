using Hydrosphere.Flood;
using Hydrosphere.Structures;
using UnityEngine;

namespace Hydrosphere.Levels
{
    [CreateAssetMenu(fileName = "NoHouseFloodedCondition", menuName = "Hydrosphere/Win Conditions/No House Flooded")]
    public class NoHouseFloodedCondition : WinCondition
    {
        [SerializeField] private FloodLevel _floodedFrom = FloodLevel.Submerged;

        [SerializeField] private bool _occupiedOnly = true;

        protected override bool IsMet()
        {
            HouseStructure[] houses = FindObjectsByType<HouseStructure>(FindObjectsSortMode.None);
            foreach (HouseStructure house in houses)
            {
                if (!house.IsPlaced) continue;
                if (_occupiedOnly && house.OccupantCount == 0) continue;
                if (house.CurrentFloodLevel >= _floodedFrom) return false;
            }
            return true;
        }
    }
}
