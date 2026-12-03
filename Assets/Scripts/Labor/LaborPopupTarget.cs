using System.Collections.Generic;
using Hydrosphere.Structures;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // On a colony labor only. Hover = tooltip, click = popup with stats, home and Move house.
    [RequireComponent(typeof(LaborUnit))]
    public class LaborPopupTarget : MonoBehaviour, IPopupTarget
    {
        private const float k_PercentScale = 100f;

        private LaborUnit _unit;
        private readonly LaborPopupViewModel _popupViewModel = new LaborPopupViewModel();
        private readonly HousePicker _housePicker = new HousePicker();
        private readonly List<HouseStructure> _houses = new List<HouseStructure>();

        public LaborUnit Unit => _unit;

        public Vector3 AnchorWorldPosition => transform.position;

        public bool HasPopup => true;

        private void Awake()
        {
            _unit = GetComponent<LaborUnit>();
            _popupViewModel.MoveHouse = BeginMoveHouse;
        }

        private void Update()
        {
            _housePicker.Tick();
        }

        private void OnDisable()
        {
            PopupManager.Release(this);
            _housePicker.End();
            if (_unit != null && _unit.View != null) _unit.View.SetHighlighted(false);
        }

        public void FillTooltip(TooltipViewModel tooltip)
        {
            tooltip.Head = _unit.DisplayName;
            AddSummaryLines(tooltip);
            tooltip.AddMinorLine("Click for details");
        }

        public PopupViewModel GetPopup()
        {
            _popupViewModel.ClearText();
            _popupViewModel.Head = _unit.DisplayName;

            AddSummaryLines(_popupViewModel);
            _popupViewModel.AddLine($"Home: {GetHomeText()}");
            AddLeaveLines(_popupViewModel);

            foreach (JobType job in Jobs.All)
                _popupViewModel.AddMinorLine($"{Jobs.GetName(job)} {_unit.GetStat(job)}");

            _popupViewModel.CanMoveHouse = LaborRecruitment.HasHouseWithRoom(_unit.AssignedHome);
            if (!_popupViewModel.CanMoveHouse) _popupViewModel.AddMinorLine("No other house with room");

            return _popupViewModel;
        }

        public void OnPopupShown() => _unit.View.SetHighlighted(true);

        public void OnPopupHidden() => _unit.View.SetHighlighted(false);

        private void BeginMoveHouse()
        {
            LaborRecruitment.GetHousesWithRoom(_houses, _unit.AssignedHome);
            _housePicker.Begin(_houses, OnHousePicked);
        }

        private void OnHousePicked(HouseStructure house)
        {
            // Still a labor and the house still has room
            if (_unit != null && _unit.IsLabor && house.CanTakeOccupant) _unit.MoveToHouse(house);
        }

        private void AddSummaryLines(TextBlockViewModel viewModel)
        {
            viewModel.AddLine($"Happiness {FormatPercent(_unit.Happiness)}");
            viewModel.AddLine($"Energy {FormatPercent(_unit.EnergyFraction)} ({_unit.EnergyZone})");
            viewModel.AddLine(GetStatusText());
        }

        private void AddLeaveLines(TextBlockViewModel viewModel)
        {
            if (_unit.IsPermanent)
            {
                viewModel.AddMinorLine("Permanent: never leaves");
                return;
            }

            LaborManager manager = LaborManager.Instance;

            if (_unit.UnhappyDays > 0 && manager != null)
            {
                int daysLeft = Mathf.Max(0, manager.UnhappyDaysBeforeLeaving - _unit.UnhappyDays);
                viewModel.AddMinorLine($"Unhappy: leaves in {daysLeft} day(s)");
            }
            else if (_unit.Happiness <= LaborUnit.k_MeterMin)
            {
                viewModel.AddMinorLine("Unhappy: will leave if this lasts");
            }
        }

        private string GetStatusText()
        {
            switch (_unit.RestState)
            {
                case LaborRestState.WalkingHome: return "Walking home";
                case LaborRestState.SleepingHome: return "Sleeping at home";
                case LaborRestState.SleepingOutside: return "Sleeping outside";
            }

            if (_unit.IsIdle) return "Idle";

            string job = Jobs.GetName(_unit.AssignedJob);
            bool nightShift = LaborManager.Instance != null && LaborManager.Instance.IsNight;
            return nightShift ? $"{job} (night shift)" : job;
        }

        private string GetHomeText()
        {
            HouseStructure home = _unit.AssignedHome;
            if (home == null) return "None";

            string houseName = home.Data != null ? home.Data.StructureName : home.name;
            return $"{houseName} at {home.GridPosition}";
        }

        private static string FormatPercent(float value) => $"{value * k_PercentScale:0}%";
    }
}
