using System.Collections.Generic;
using Hydrosphere.Structures;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // On a wild animal only Hover = tooltip, click = recruit popup.
    [RequireComponent(typeof(LaborUnit))]
    public class WildRecruitTarget : MonoBehaviour, IPopupTarget
    {
        private LaborUnit _unit;
        private readonly RecruitPopupViewModel _popupViewModel = new RecruitPopupViewModel();
        private readonly HousePicker _housePicker = new HousePicker();
        private readonly List<HouseStructure> _houses = new List<HouseStructure>();

        public Vector3 AnchorWorldPosition => transform.position;

        public bool HasPopup => true;

        private void Awake()
        {
            _unit = GetComponent<LaborUnit>();
            _popupViewModel.Recruit = BeginHousePick;
        }

        private void Update()
        {
            _housePicker.Tick();
        }

        private void OnDisable()
        {
            PopupManager.Release(this);
            _housePicker.End();
        }

        public void FillTooltip(TooltipViewModel tooltip)
        {
            tooltip.Head = $"Wild {_unit.DisplayName}";
            tooltip.AddMinorLine("Click to recruit");
        }

        public PopupViewModel GetPopup()
        {
            _popupViewModel.ClearText();
            _popupViewModel.Head = $"Wild {_unit.DisplayName}";

            IReadOnlyList<ResourceAmount> cost = LaborRecruitment.GetCost(_unit);
            ResourceInventory inventory = ResourceInventory.Instance;

            if (cost.Count == 0) _popupViewModel.AddLine("Free to recruit");

            for (int i = 0; i < cost.Count; i++)
            {
                int have = inventory != null ? inventory.Get(cost[i].Type) : 0;
                _popupViewModel.AddLine($"{cost[i].Type} {have} / {cost[i].Amount}");
            }

            _popupViewModel.CanRecruit = LaborRecruitment.CanRecruit(_unit, out string reason);
            _popupViewModel.AddMinorLine(reason);

            return _popupViewModel;
        }

        public void OnPopupShown() { }

        public void OnPopupHidden() { }

        // Recruit button: choose which house it moves into
        private void BeginHousePick()
        {
            LaborRecruitment.GetHousesWithRoom(_houses);
            _housePicker.Begin(_houses, OnHousePicked);
        }

        // Turns Labor and destroys this component on success
        private void OnHousePicked(HouseStructure house) => LaborRecruitment.TryRecruit(_unit, house);
    }
}
