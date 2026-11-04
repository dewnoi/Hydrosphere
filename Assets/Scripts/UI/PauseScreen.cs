using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Route only button the logic do in PauseController
    public class PauseScreen : ScreenBase
    {
        private const string k_ResumeButtonName = "ResumeButton";
        private const string k_SettingsButtonName = "SettingsButton";
        private const string k_HomeButtonName = "HomeButton";
        private const string k_QuitButtonName = "QuitButton";

        [SerializeField] private ScreenBase _settingsScreen = null;

        // Scene name in Build Settings.
        [SerializeField] private string _homeSceneName = "MainMenu";

        private Button _resumeButton;
        private Button _settingsButton;
        private Button _homeButton;
        private Button _quitButton;

        protected override void Bind()
        {
            _resumeButton = RequireElement<Button>(k_ResumeButtonName);
            _settingsButton = RequireElement<Button>(k_SettingsButtonName);
            _homeButton = RequireElement<Button>(k_HomeButtonName);
            _quitButton = RequireElement<Button>(k_QuitButtonName);

            if (_resumeButton != null) _resumeButton.clicked += OnResumeClicked;
            if (_settingsButton != null) _settingsButton.clicked += OnSettingsClicked;
            if (_homeButton != null) _homeButton.clicked += OnHomeClicked;
            if (_quitButton != null) _quitButton.clicked += OnQuitClicked;
        }

        protected override void Unbind()
        {
            if (_resumeButton != null) _resumeButton.clicked -= OnResumeClicked;
            if (_settingsButton != null) _settingsButton.clicked -= OnSettingsClicked;
            if (_homeButton != null) _homeButton.clicked -= OnHomeClicked;
            if (_quitButton != null) _quitButton.clicked -= OnQuitClicked;
        }

        // Pop empty let PauseController resume
        private void OnResumeClicked()
        {
            ScreenManager.Instance.PopScreen();
        }

        private void OnSettingsClicked()
        {
            ScreenManager.Instance.Push(_settingsScreen);
        }

        private void OnHomeClicked()
        {
            SceneLoader.TryLoad(_homeSceneName);
        }

        private void OnQuitClicked()
        {
            Application.Quit();
        }
    }
}
