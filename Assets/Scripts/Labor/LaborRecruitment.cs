using System.Collections.Generic;
using Hydrosphere.Structures;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Rules for turning a wild animal into Labor.
    public static class LaborRecruitment
    {
        public static IReadOnlyList<ResourceAmount> GetCost(LaborUnit unit)
        {
            LaborDefinition definition = unit != null ? unit.Definition : null;
            return definition != null ? definition.RecruitCost : System.Array.Empty<ResourceAmount>();
        }

        public static bool CanRecruit(LaborUnit unit, out string reason)
        {
            reason = null;

            if (unit == null || !unit.IsWild)
            {
                reason = "Already recruited";
                return false;
            }

            IReadOnlyList<ResourceAmount> cost = GetCost(unit);
            ResourceInventory inventory = ResourceInventory.Instance;

            for (int i = 0; i < cost.Count; i++)
            {
                int have = inventory != null ? inventory.Get(cost[i].Type) : 0;
                if (have < cost[i].Amount)
                {
                    reason = $"Not enough {cost[i].Type}";
                    return false;
                }
            }

            if (!HasHouseWithRoom())
            {
                reason = "No free house slot";
                return false;
            }

            return true;
        }

        // Spend, move in, become Labor.
        public static bool TryRecruit(LaborUnit unit, HouseStructure house)
        {
            if (house == null || !house.CanTakeOccupant) return false;
            if (!CanRecruit(unit, out string reason))
            {
                Debug.Log($"[LaborRecruitment] Can't recruit {unit?.DisplayName}: {reason}");
                return false;
            }

            ResourceInventory inventory = ResourceInventory.Instance;
            IReadOnlyList<ResourceAmount> cost = GetCost(unit);
            if (cost.Count > 0 && (inventory == null || !inventory.TrySpend(cost))) return false;

            unit.SetType(LaborType.Labor);
            house.AddOccupant(unit);

            Debug.Log($"[LaborRecruitment] {unit.DisplayName} joined, lives in {house.name}");
            return true;
        }

        public static bool HasHouseWithRoom(HouseStructure exclude = null)
        {
            foreach (HouseStructure house in FindHouses())
                if (house != exclude && house.CanTakeOccupant) return true;

            return false;
        }

        public static HouseStructure FindHouseWithRoom(LaborSpecies species, HouseStructure exclude = null)
        {
            HouseStructure fallback = null;

            foreach (HouseStructure house in FindHouses())
            {
                if (house == exclude || !house.CanTakeOccupant) continue;

                for (int i = 0; i < house.Occupants.Count; i++)
                    if (house.Occupants[i] != null && house.Occupants[i].Species == species) return house;

                if (fallback == null) fallback = house;
            }

            return fallback;
        }

        public static void GetHousesWithRoom(List<HouseStructure> result, HouseStructure exclude = null)
        {
            result.Clear();

            foreach (HouseStructure house in FindHouses())
                if (house != exclude && house.CanTakeOccupant) result.Add(house);
        }

        private static HouseStructure[] FindHouses()
            => Object.FindObjectsByType<HouseStructure>(FindObjectsSortMode.None);
    }
}
