using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class MainMenuScreen : ScreenBase
    {
        private const string k_PlayButtonName = "PlayButton";
        private const string k_SettingsButtonName = "SettingsButton";
        private const string k_QuitButtonName = "QuitButton";
        private const string k_NewGameButton = "NewGameButton";

        private const string k_FreePlayHolder = "FreePlaySample";
        //private const string k_ContinueButton = "ContinueButton";

        [SerializeField] private ScreenBase _levelSelectScreen = null;
        [SerializeField] private ScreenBase _settingsScreen = null;

        private Button _playButton;
        private Button _settingsButton;
        private Button _quitButton;
        private Button _newGameButton;
        //private Button _continueButton;

        protected override void Bind()
        {
            _playButton = RequireElement<Button>(k_PlayButtonName);
            _settingsButton = RequireElement<Button>(k_SettingsButtonName);
            _quitButton = RequireElement<Button>(k_QuitButtonName);
            // What for actual free-play and saving exist.
            _newGameButton = RequireElement<Button>(k_NewGameButton);
            //_continueButton = RequireElement<Button>(k_ContinueButton);

            if (_playButton != null) _playButton.clicked += OnPlayClicked;
            if (_settingsButton != null) _settingsButton.clicked += OnSettingClicked;
            if (_quitButton != null) _quitButton.clicked += OnQuitClicked;
            if (_newGameButton != null) _newGameButton.clicked += OnNewGameClicked;
        }

        protected override void Unbind()
        {
            if (_playButton != null) _playButton.clicked -= OnPlayClicked;
            if (_settingsButton != null) _settingsButton.clicked -= OnSettingClicked;
            if (_quitButton != null) _quitButton.clicked -= OnQuitClicked;
            if (_newGameButton != null) _newGameButton.clicked -= OnNewGameClicked;
        }

        private void OnNewGameClicked()
        {
            SceneLoader.TryLoad(k_FreePlayHolder);
        }

        private void OnPlayClicked()
        {
            ScreenManager.Instance.Push(_levelSelectScreen);
        }

        private void OnSettingClicked()
        {
            ScreenManager.Instance.Push(_settingsScreen);
        }

        private void OnQuitClicked()
        {
            Application.Quit();
        }
    }
}
