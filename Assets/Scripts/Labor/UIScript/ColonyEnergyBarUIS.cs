using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.UI;
using Hydrosphere.Utility;

namespace Hydrosphere.Labor
{
    [RequireComponent(typeof(UIDocument))]
    public class ColonyEnergyBarUIS : MonoBehaviour
    {
        private const string k_FillName = "ColonyEnergyFill";
        private const string k_NightShiftLabelName = "NightShiftLabel";

        private const float k_RefreshSeconds = 0.25f;

        [SerializeField] private Color _normalColor = new Color(0.36f, 0.75f, 0.43f);
        [SerializeField] private Color _overworkedColor = new Color(0.91f, 0.67f, 0.24f);
        [SerializeField] private Color _exhaustedColor = new Color(0.84f, 0.31f, 0.27f);

        private UIDocument _document;
        private VisualElement _fill;
        private Label _nightShiftLabel;
        private float _refreshTimer;

        private VisualElement _root;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void Start()
        {
            _root = _document.rootVisualElement;
            if (_root == null) return;
            
            _fill = Require<VisualElement>(k_FillName);
            if (_fill == null) return;

            _nightShiftLabel = _root.Q<Label>(k_NightShiftLabelName);

            Refresh();
        }

        private void Update()
        {
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;

            _refreshTimer = k_RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            LaborManager manager = LaborManager.Instance;
            if (manager == null) return;

            manager.GetColonyEnergy(out float average, out int overworked, out int exhausted);

            string text = $"Energy {average * 100f:0}%";
            if (exhausted > 0) text += $" · {exhausted} exhausted";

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

        protected T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? _root, name, GetType().Name);
    }
}
