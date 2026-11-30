using UnityEngine.UIElements;
using Hydrosphere.Utility;

namespace Hydrosphere.UI
{
    public readonly struct LevelCompleteData
    {
        public readonly string LevelName;
        public readonly string NextSceneName; 

        public LevelCompleteData(string levelName, string nextSceneName)
        {
            LevelName = levelName;
            NextSceneName = nextSceneName;
        }
    }

    public class LevelCompleteWindow : WindowUI<LevelCompleteData>
    {

        private const string k_TitleName = "Title"; 
        private const string k_NextButtonName = "NextButton"; 
        private const string k_NextButtonText = "Proceed"; 

        protected override string WindowName => "LevelCompleteLayer";
        protected override bool CanClose => false;

        private Label _title;
        private Button _nextButton;

        private string _nextSceneName; 

        protected override void OnWindowEnabled()
        {
            _title = Require<Label>(k_TitleName, Window);
            _nextButton = Require<Button>(k_NextButtonName, Window);

            _nextButton.text = k_NextButtonText;
            if (_nextButton != null) _nextButton.clicked += OnNext;
        }

        protected override void OnWindowDisabled()
        {
            if (_nextButton != null) _nextButton.clicked -= OnNext;
            _title = null;
            _nextButton = null;
        }

        protected override void OnDataSet(LevelCompleteData d)
        {
            if (_title != null) _title.text = $"{d.LevelName} Clear!";
            _nextSceneName = d.NextSceneName;
        }   

        private void OnNext() 
        { 
            DisableWindow();
            SceneLoader.TryLoad(_nextSceneName);
        }
    }
}