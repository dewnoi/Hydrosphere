using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Structures
{
    public class WaterGateMenuUIS : FloatingPopupUIS
    {
        public static WaterGateMenuUIS Instance { get; private set; }

        private SliderInt _slider;
        private Action<int> _onValueChanged;

        protected override void Awake()
        {
            base.Awake();
            Instance = this;

            _slider = Document.rootVisualElement.Q<SliderInt>("SliderInt");
            _slider.RegisterValueChangedCallback(evt => _onValueChanged?.Invoke(evt.newValue));

            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowMenu(Vector2 screenPosition, string head, string line1, string line2, int value, int lowValue, int highValue, Action<int> onValueChanged)
        {
            _onValueChanged = onValueChanged;

            _slider.lowValue = lowValue;
            _slider.highValue = highValue;
            
            _slider.SetValueWithoutNotify(value);

            Show(screenPosition, head, line1, line2);
        }
    }
}
