using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class WaterGatePopupView : PopupView<WaterGatePopupViewModel>
    {
        private const string k_SliderName = "FlowSlider";

        private SliderInt _slider;

        protected override void Bind()
        {
            _slider = Require<SliderInt>(k_SliderName);
            if (_slider != null) _slider.RegisterValueChangedCallback(OnSliderChanged);
        }

        protected override void Unbind()
        {
            if (_slider != null) _slider.UnregisterValueChangedCallback(OnSliderChanged);
        }

        protected override void OnRefresh(WaterGatePopupViewModel viewModel)
        {
            if (_slider == null) return;

            _slider.lowValue = 0;
            _slider.highValue = viewModel.MaxStep;
            _slider.SetValueWithoutNotify(viewModel.Step);
        }

        private void OnSliderChanged(ChangeEvent<int> evt)
        {
            ViewModel?.SetStep?.Invoke(evt.newValue);
        }
    }
}
