using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class WaterPortPopupView : PopupView<WaterPortPopupViewModel>
    {
        private const string k_ProgressName = "Progress";
        private const string k_InputButtonName = "InputButton";
        private const string k_OutputButtonName = "OutputButton";

        private ProgressBar _progress;
        private Button _inputButton;
        private Button _outputButton;

        protected override void Bind()
        {
            _progress = Require<ProgressBar>(k_ProgressName);
            _inputButton = Require<Button>(k_InputButtonName);
            _outputButton = Require<Button>(k_OutputButtonName);

            if (_progress != null)
            {
                _progress.lowValue = 0f;
                _progress.highValue = 1f;
            }
            if (_inputButton != null) _inputButton.clicked += OnInputClicked;
            if (_outputButton != null) _outputButton.clicked += OnOutputClicked;
        }

        protected override void Unbind()
        {
            if (_inputButton != null) _inputButton.clicked -= OnInputClicked;
            if (_outputButton != null) _outputButton.clicked -= OnOutputClicked;
        }

        protected override void OnRefresh(WaterPortPopupViewModel viewModel)
        {
            if (_progress == null) return;

            _progress.style.display = viewModel.HasProgress ? DisplayStyle.Flex : DisplayStyle.None;
            if (!viewModel.HasProgress) return;

            _progress.value = viewModel.Progress;
            _progress.title = viewModel.ProgressTitle;
        }

        private void OnInputClicked()
        {
            ViewModel?.PickInput?.Invoke();
        }

        private void OnOutputClicked()
        {
            ViewModel?.PickOutput?.Invoke();
        }
    }
}
