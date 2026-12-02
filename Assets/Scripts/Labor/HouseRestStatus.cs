using System.Text;
using Hydrosphere.Structures;
using Hydrosphere.UI;
using UnityEngine;

namespace Hydrosphere.Labor
{
    public class HouseRestStatus : MonoBehaviour, IPopupStatusSource
    {
        private HouseStructure _house;
        private readonly StringBuilder _names = new StringBuilder();

        public static void Ensure(HouseStructure house)
        {
            if (house == null || house.GetComponent<HouseRestStatus>() != null) return;

            house.gameObject.AddComponent<HouseRestStatus>()._house = house;
        }

        public void AddStatusLines(TextBlockViewModel viewModel)
        {
            if (_house == null) return;

            _names.Clear();

            foreach (LaborUnit unit in _house.Occupants)
            {
                if (unit == null || unit.RestState != LaborRestState.SleepingHome) continue;

                if (_names.Length > 0) _names.Append(", ");
                _names.Append(unit.DisplayName);
            }

            if (_names.Length > 0) viewModel.AddMinorLine($"Sleeping: {_names}");
        }
    }
}
