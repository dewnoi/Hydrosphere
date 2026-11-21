using UnityEngine.UIElements;
using Hydrosphere.Utility;

namespace Hydrosphere.UI
{
    public class LevelFailWindow : WindowUI
    {

        private const string k_TitleName = "Title"; 
        private const string k_TitleText = "You failed...";
        private const string k_HomeButtonName = "HomeButton"; 
        private const string k_HomeButtonText = "To Main menu"; 
        private const string k_RestartButtonName = "RestartButton"; 
        private const string k_RestartButtonText = "Restart"; 
        private const string k_MainMenuName = "MainMenu";

        protected override string WindowName => "LevelFailLayer";

        protected override bool CanClose => false;

        private Label _title;
        private Button _HomeButton;
        private Button _RestartButton;

        private string _nextSceneName; 

        protected override void OnWindowEnabled()
        {
            _title = Require<Label>(k_TitleName, Window);
            _HomeButton = Require<Button>(k_HomeButtonName, Window);
            _RestartButton = Require<Button>(k_RestartButtonName, Window);

            _title.text = k_TitleText; 
            _HomeButton.text = k_HomeButtonText;
            _RestartButton.text = k_RestartButtonText;

            if (_HomeButton != null) _HomeButton.clicked += OnQuit;
            if (_RestartButton != null) _RestartButton.clicked += OnRestart;

        }

        protected override void OnWindowDisabled()
        {
            if (_HomeButton != null) _HomeButton.clicked -= OnQuit;
            if (_RestartButton != null) _RestartButton.clicked -= OnRestart;
            _title = null;

            _HomeButton = null;
            _RestartButton = null;
        }

        private void OnQuit() 
        { 
            Close(); 
            SceneLoader.TryLoad(k_MainMenuName);
        }

        private void OnRestart() 
        { 
            Close(); 
            SceneLoader.TryReload();
        }
    }
}