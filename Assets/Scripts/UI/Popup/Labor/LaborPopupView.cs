using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class LaborPopupView : PopupView<LaborPopupViewModel>
    {
        private const string k_MoveHouseButtonName = "MoveHouseButton";

        private Button _moveHouseButton;

        protected override void Bind()
        {
            _moveHouseButton = Require<Button>(k_MoveHouseButtonName);
            if (_moveHouseButton != null) _moveHouseButton.clicked += OnMoveHouseClicked;
        }

        protected override void Unbind()
        {
            if (_moveHouseButton != null) _moveHouseButton.clicked -= OnMoveHouseClicked;
        }

        protected override void OnRefresh(LaborPopupViewModel viewModel)
        {
            if (_moveHouseButton != null) _moveHouseButton.SetEnabled(viewModel.CanMoveHouse);
        }

        private void OnMoveHouseClicked()
        {
            ViewModel?.MoveHouse?.Invoke();
        }
    }
}
