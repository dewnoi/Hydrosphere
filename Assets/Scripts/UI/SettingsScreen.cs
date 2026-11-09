using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // leave it blank for now
    public class SettingsScreen : ScreenBase
    {
        private const string k_BackButtonName = "BackButton";

        private Button _backButton;

        protected override void Bind()
        {
            _backButton = RequireElement<Button>(k_BackButtonName);

            if (_backButton != null) _backButton.clicked += OnBackClicked;
        }

        protected override void Unbind()
        {
            if (_backButton != null) _backButton.clicked -= OnBackClicked;
        }

        private void OnBackClicked()
        {
            ScreenManager.Instance.PopScreen();
        }
    }
}
