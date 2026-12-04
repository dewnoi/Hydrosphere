using Hydrosphere.Flood;
using Hydrosphere.Structures;
using UnityEngine;

namespace Hydrosphere.Levels
{
    [CreateAssetMenu(fileName = "NoHouseFloodedCondition", menuName = "Hydrosphere/Win Conditions/No House Flooded")]
    public class NoHouseFloodedCondition : WinCondition
    {
        [SerializeField] private FloodLevel _floodedFrom = FloodLevel.Submerged;

        protected override bool IsMet()
        {
            HouseStructure[] houses = FindObjectsByType<HouseStructure>(FindObjectsSortMode.None);
            foreach (HouseStructure house in houses)
            {
                if (!house.IsPlaced) continue;
                if (house.CurrentFloodLevel >= _floodedFrom) return false;
            }
            return true;
        }
    }
}
