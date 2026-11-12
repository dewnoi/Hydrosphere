using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class GatherPopupView : PopupView<GatherPopupViewModel>
    {
        private const string k_GatherButtonName = "GatherButton";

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
            if (_gatherButton != null) _gatherButton.SetEnabled(viewModel.CanGather);
        }

        private void OnGatherClicked()
        {
            ViewModel?.Gather?.Invoke();
        }
    }
}
