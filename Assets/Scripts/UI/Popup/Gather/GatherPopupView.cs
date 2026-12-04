using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class GatherPopupView : PopupView<GatherPopupViewModel>
    {
        private const string k_GatherButtonName = "GatherButton";
        private const string k_GatherText = "Gather";
        private const string k_CancelText = "Cancel";

        private Button _gatherButton;

        protected override void Bind()
        {
            _gatherButton = Require<Button>(k_GatherButtonName);
            if (_gatherButton != null) _gatherButton.clicked += OnGatherClicked;
        }

        protected override void Unbind()
        {
            if (_gatherButton != null) _gatherButton.clicked -= OnGatherClicked;
        }

        protected override void OnRefresh(GatherPopupViewModel viewModel)
        {
            if (_gatherButton == null) return;

            _gatherButton.text = viewModel.HasJob ? k_CancelText : k_GatherText;
            _gatherButton.SetEnabled(viewModel.HasJob || viewModel.CanGather);
        }

        private void OnGatherClicked()
        {
            if (ViewModel == null) return;

            if (ViewModel.HasJob) ViewModel.Cancel?.Invoke();
            else ViewModel.Gather?.Invoke();
        }
    }
}
