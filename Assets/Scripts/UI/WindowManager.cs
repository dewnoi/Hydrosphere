using TMPro;
using UnityEditor.Search;
using UnityEngine;
namespace Hydrosphere.UI
{
    public class WindowManager : MonoBehaviour {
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

            setWindowData(_levelCompleteWindow); 
            _levelCompleteWindow.Show(new LevelCompleteData(title, sceneName));
        }
    
        public void ShowFailWindow(string failDescription)
        {
            if (_isDisplay) return; 

            setWindowData(_levelFailWindow); 
            _levelFailWindow.Show(new LevelFailData(failDescription));
        }

        private void setWindowData(WindowUI window)
        {
            _isDisplay = true; 
            _currentWindow = window; 
        }

        public void CloseWindow()
        {
            if (_isDisplay) return; 

            _isDisplay = false; 
            _currentWindow.Close(); 
        }
    }
}