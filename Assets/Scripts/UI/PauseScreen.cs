using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Route only button the logic do in PauseController
    public class PauseScreen : ScreenBase
    {
        private const string k_ResumeButtonName = "ResumeButton";
        private const string k_RestartButtonName = "RestartButton";
        private const string k_SaveButtonName = "SaveButton";
        private const string k_LoadButtonName = "LoadButton";
        private const string k_SettingsButtonName = "SettingsButton";
        private const string k_HomeButtonName = "HomeButton";
        private const string k_QuitButtonName = "QuitButton";

        [SerializeField] private ScreenBase _settingsScreen = null;

        // Scene name in Build Settings.
        [SerializeField] private string _homeSceneName = "MainMenu";

        private Button _resumeButton;
        private Button _restartButton;
        private Button _saveButton;
        private Button _loadButton;
        private Button _settingsButton;
        private Button _homeButton;
        private Button _quitButton;

        protected override void Bind()
        {
            _resumeButton = RequireElement<Button>(k_ResumeButtonName);
            _restartButton = RequireElement<Button>(k_RestartButtonName);
            _saveButton = RequireElement<Button>(k_SaveButtonName);
            _loadButton = RequireElement<Button>(k_LoadButtonName);
            _settingsButton = RequireElement<Button>(k_SettingsButtonName);
            _homeButton = RequireElement<Button>(k_HomeButtonName);
            _quitButton = RequireElement<Button>(k_QuitButtonName);

            if (_resumeButton != null) _resumeButton.clicked += OnResumeClicked;
            if (_restartButton != null) _restartButton.clicked += OnRestartClicked;
            if (_saveButton != null) _saveButton.clicked += OnSaveClicked;
            if (_loadButton != null) _loadButton.clicked += OnLoadClicked;
            if (_settingsButton != null) _settingsButton.clicked += OnSettingsClicked;
            if (_homeButton != null) _homeButton.clicked += OnHomeClicked;
            if (_quitButton != null) _quitButton.clicked += OnQuitClicked;
        }

        protected override void Unbind()
        {
            if (_resumeButton != null) _resumeButton.clicked -= OnResumeClicked;
            if (_restartButton != null) _restartButton.clicked -= OnRestartClicked;
            if (_saveButton != null) _saveButton.clicked -= OnSaveClicked;
            if (_loadButton != null) _loadButton.clicked -= OnLoadClicked;
            if (_settingsButton != null) _settingsButton.clicked -= OnSettingsClicked;
            if (_homeButton != null) _homeButton.clicked -= OnHomeClicked;
            if (_quitButton != null) _quitButton.clicked -= OnQuitClicked;
        }

        // Restart/Save-Load depend on current session
        protected override void OnShow()
        {
            bool isFreePlay = GameSession.Type == SessionType.FreePlay;
            SetButtonShown(_restartButton, !isFreePlay);
            SetButtonShown(_saveButton, isFreePlay);
            SetButtonShown(_loadButton, isFreePlay);
        }

        private static void SetButtonShown(Button button, bool isShown)
        {
            if (button == null) return;
            button.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Pop empty let PauseController resume
        private void OnResumeClicked()
        {
            ScreenManager.Instance.PopScreen();
        }

        private void OnRestartClicked()
        {
            SceneLoader.TryReload();
        }

        private void OnSaveClicked()
        {
            Debug.Log($"[PauseScreen] Save Clicked");
        }

        private void OnLoadClicked()
        {
            Debug.Log($"[PauseScreen] Load Clicked");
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
