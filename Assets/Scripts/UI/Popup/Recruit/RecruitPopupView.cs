using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class RecruitPopupView : PopupView<RecruitPopupViewModel>
    {
        private const string k_RecruitButtonName = "RecruitButton";

        private Button _recruitButton;

        protected override void Bind()
        {
            _recruitButton = Require<Button>(k_RecruitButtonName);
            if (_recruitButton != null) _recruitButton.clicked += OnRecruitClicked;
        }

        protected override void Unbind()
        {
            if (_recruitButton != null) _recruitButton.clicked -= OnRecruitClicked;
        }

        protected override void OnRefresh(RecruitPopupViewModel viewModel)
        {
            if (_recruitButton != null) _recruitButton.SetEnabled(viewModel.CanRecruit);
        }

        private void OnRecruitClicked()
        {
            ViewModel?.Recruit?.Invoke();
        }
    }
}
