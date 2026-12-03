using UnityEngine.UIElements;
using Hydrosphere.Utility;

namespace Hydrosphere.UI
{
    public readonly struct LevelFailData
    {
        public readonly string FailDescription;

        public LevelFailData(string failDescription)
        {
            FailDescription = failDescription; 
        }
    }
    public class LevelFailWindow : WindowUI<LevelFailData>
    {

        private const string k_TitleName = "Title"; 
        private const string k_TitleText = "You failed...";
        private const string k_DescriptionName = "Description"; 
        private const string k_HomeButtonName = "HomeButton"; 
        private const string k_HomeButtonText = "To Main menu"; 
        private const string k_RestartButtonName = "RestartButton"; 
        private const string k_RestartButtonText = "Restart"; 
        private const string k_MainMenuName = "MainMenu";

        protected override string WindowName => "LevelFailLayer";

        protected override bool CanClose => false;

        private Label _title;
        private Label _description;

        protected override void OnWindowEnabled()
        {
            _title = Require<Label>(k_TitleName, Window);
            _description = Require<Label>(k_DescriptionName, Window);
            if (_title != null) _title.text = k_TitleText;

            BindButton(k_HomeButtonName, OnQuit, k_HomeButtonText);
            BindButton(k_RestartButtonName, OnRestart, k_RestartButtonText);
        }

        protected override void OnWindowDisabled()
        {
            _title = null;
            _description = null;
        }

        protected override void OnDataSet(LevelFailData d)
        {
            if (_description != null) _description.text = d.FailDescription;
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