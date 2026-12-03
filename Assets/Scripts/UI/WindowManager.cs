using UnityEngine;

namespace Hydrosphere.UI
{
    public class WindowManager : MonoBehaviour
    {
        public static WindowManager Instance {get; private set; }
        [SerializeField] private LevelCompleteWindow _levelCompleteWindow;
        [SerializeField] private LevelFailWindow _levelFailWindow;
        [SerializeField] private TutorialWindow _tutorialWindow;

        private WindowUI _currentWindow = null;

        // ask it instead of keeping a flag
        private bool IsDisplaying => _currentWindow != null && _currentWindow.IsOpen;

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
            if (!TryShowResult()) return;

            _currentWindow = _levelCompleteWindow;
            _levelCompleteWindow.Show(new LevelCompleteData(title, sceneName));
        }

        public void ShowFailWindow(string failDescription)
        {
            if (!TryShowResult()) return;

            _currentWindow = _levelFailWindow;
            _levelFailWindow.Show(new LevelFailData(failDescription));
        }

        public void ShowTutorial(TutorialData data)
        {
            if (data == null || data.Pages == null || data.Pages.Count == 0)
            {
                Debug.LogWarning("[WindowManager]: Tutorial has no pages");
                return;
            }

            if (IsDisplaying) return;

            _currentWindow = _tutorialWindow;
            _tutorialWindow.Show(data);
        }

        private bool IsResultWindow(WindowUI window)
            => window == _levelCompleteWindow || window == _levelFailWindow;

        // Result windows replace any other open window
        private bool TryShowResult()
        {
            if (!IsDisplaying) return true;
            if (IsResultWindow(_currentWindow)) return false;

            _currentWindow.Close();
            return true;
        }

        public void CloseWindow()
        {
            if (!IsDisplaying) return;

            _currentWindow.Close();
            _currentWindow = null;
        }
    }
}