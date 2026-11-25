using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Calendar;

namespace Hydrosphere.UI
{
    public class WindowManager : MonoBehaviour, IBackHandler
    {
        public static WindowManager Instance {get; private set; }
        [SerializeField] private LevelCompleteWindow _levelCompleteWindow;
        [SerializeField] private LevelFailWindow _levelFailWindow;
        
        private bool _isDisplay = false; 
        private WindowUI _currentWindow = null; 

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this); 
                return; 
            }

            Instance = this; 
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null; 
        }

        private void Start()
        {
            _levelCompleteWindow.Close();
            _levelFailWindow.Close();
        }
        public void ShowCompleteWindow(string title, string sceneName)
        {
            if (_isDisplay) return; 

            setWindow(_levelCompleteWindow); 
            _levelCompleteWindow.Show(new LevelCompleteData(title, sceneName));
        }
    
        public void ShowFailWindow(string failDescription)
        {
            if (_isDisplay) return; 

            setWindow(_levelFailWindow); 
            _levelFailWindow.Show(new LevelFailData(failDescription));
        }

        private void setWindow(WindowUI window)
        {
            _isDisplay = true; 
            _currentWindow = window;  

            BackStack.Push(this); 
        }

        public void HandleBack()
        {
            CloseWindow(); 
        }

        public void CloseWindow()
        {
            if (_isDisplay) return; 
            
            _isDisplay = false; 
            _currentWindow.Close(); 
            _currentWindow = null; 

            BackStack.Remove(this); 

        }
    }
}