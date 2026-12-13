using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.Utility;
using Hydrosphere.Labor;

namespace Hydrosphere.UI
{
    public class ColonyEnergyBarUIS : HudUIS
    {
        private const string k_FillName = "ColonyEnergyFill";
        private const string k_NightShiftLabelName = "NightShiftLabel";

        private const float k_RefreshSeconds = 0.25f;

        [SerializeField] private Color _normalColor = new Color(0.36f, 0.75f, 0.43f);
        [SerializeField] private Color _overworkedColor = new Color(0.91f, 0.67f, 0.24f);
        [SerializeField] private Color _exhaustedColor = new Color(0.84f, 0.31f, 0.27f);

        private VisualElement _fill;
        private Label _nightShiftLabel;

        protected override float RefreshSeconds => k_RefreshSeconds;

        protected override void Bind()
        {
            _fill = Require<VisualElement>(k_FillName);
            if (_fill == null) return;

            _nightShiftLabel = Root.Q<Label>(k_NightShiftLabelName);
        }

        protected override void Unbind()
        {
            _fill = null;
            _nightShiftLabel = null;
        }

        protected override void Refresh()
        {
            if (_fill == null) return;

            LaborManager manager = LaborManager.Instance;
            if (manager == null) return;

            float average = manager.GetAverageColonyEnergy();

            _fill.style.width = Length.Percent(average * 100f);
            _fill.style.backgroundColor = GetColor(average, manager.OverworkThresholdFraction);

            RefreshNightShiftLabel(manager);
        }

        private void RefreshNightShiftLabel(LaborManager manager)
        {
            if (_nightShiftLabel == null) return;

            bool show = manager.NightShift || manager.IsNight;
            _nightShiftLabel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;

            _nightShiftLabel.text = manager.NightShift
                ? $"Night shift: ON ({Keybinds.ToggleNightShift})"
                : $"Night shift: OFF ({Keybinds.ToggleNightShift})";
        }

        // Same zones as one labor, applied to the average
        private Color GetColor(float average, float overworkFraction)
        {
            if (average <= 0f) return _exhaustedColor;
            return average <= overworkFraction ? _overworkedColor : _normalColor;
        }
    }
}