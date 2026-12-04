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

        private string _nextSceneName;

        protected override void OnWindowEnabled()
        {
            _title = Require<Label>(k_TitleName, Window);
            BindButton(k_NextButtonName, OnNext, k_NextButtonText);
        }

        protected override void OnWindowDisabled()
        {
            _title = null;
        }

        protected override void OnDataSet(LevelCompleteData d)
        {
            if (_title != null) _title.text = $"{d.LevelName} Clear!";
            _nextSceneName = d.NextSceneName;
        }   

        private void OnNext() 
        { 
            Close();
            SceneLoader.TryLoad(_nextSceneName);
        }
    }
}