using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.Calendar;
using Hydrosphere.Utility;

namespace Hydrosphere.UI
{
    // Pause / fast forward / super fast forward buttons.
    [RequireComponent(typeof(UIDocument))]
    public class TimeControlUIS : MonoBehaviour
    {
        private const string k_PauseButtonName = "PauseButton";
        private const string k_PausePictureName = "PauseButtonPicture";
        private const string k_PausePressedPictureName = "PauseButtonPressedPicture";
        private const string k_FastButtonName = "FastForwardButton";
        private const string k_FastPictureName = "FastForwardButtonPicture";
        private const string k_FastPressedPictureName = "FastForwardButtonPressedPicture";
        private const string k_SuperButtonName = "SuperFastForwardButton";
        private const string k_SuperPictureName = "SuperFastForwardButtonPicture";
        private const string k_SuperPressedPictureName = "SuperFastForwardPressedButtonPicture";

        private VisualElement _root;

        private Button _pauseButton;
        private Image _pausePicture;
        private Image _pausePressedPicture;

        private Button _fastButton;
        private Image _fastPicture;
        private Image _fastPressedPicture;

        private Button _superButton;
        private Image _superPicture;
        private Image _superPressedPicture;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            if (_root == null) return;

            _pauseButton = Require<Button>(_root, k_PauseButtonName);
            _pausePicture = Require<Image>(_pauseButton, k_PausePictureName);
            _pausePressedPicture = Require<Image>(_pauseButton, k_PausePressedPictureName);

            _fastButton = Require<Button>(_root, k_FastButtonName);
            _fastPicture = Require<Image>(_fastButton, k_FastPictureName);
            _fastPressedPicture = Require<Image>(_fastButton, k_FastPressedPictureName);

            _superButton = Require<Button>(_root, k_SuperButtonName);
            _superPicture = Require<Image>(_superButton, k_SuperPictureName);
            _superPressedPicture = Require<Image>(_superButton, k_SuperPressedPictureName);

            if (_pauseButton != null) _pauseButton.clicked += OnPauseClicked;
            if (_fastButton != null) _fastButton.clicked += OnFastClicked;
            if (_superButton != null) _superButton.clicked += OnSuperClicked;

            UIPointer.Register(_root);
        }

        private void OnDisable()
        {
            if (_pauseButton != null) _pauseButton.clicked -= OnPauseClicked;
            if (_fastButton != null) _fastButton.clicked -= OnFastClicked;
            if (_superButton != null) _superButton.clicked -= OnSuperClicked;

            UIPointer.Unregister(_root);
            _root = null;
        }

        private void Update()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null) return;
            
            bool isPaused = time.IsPaused;

            // Pause button follow every pause source
            SetPressed(_pausePicture, _pausePressedPicture, isPaused);
            SetPressed(_fastPicture, _fastPressedPicture, !isPaused && time.IsFastForward);
            SetPressed(_superPicture, _superPressedPicture, !isPaused && time.IsSuperFastForward);
        }

        private static bool CanUse()
        {
            if (GameInput.IsBlocked) return false;

            GameModeManager modes = GameModeManager.Instance;
            return modes == null || !modes.IsAnyModeActive;
        }

        private void OnPauseClicked()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null || !CanUse()) return;

            // Pause cancels any fast forward. Pressing it again resumes at normal speed.
            if (!time.IsPlayerPaused) CancelSpeed(time);
            time.TogglePause();
        }

        private void OnFastClicked()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null || !CanUse()) return;

            if (time.IsPlayerPaused) time.TogglePause();
            if (time.IsSuperFastForward) time.TriggerSuperFastForward();
            time.TriggerFastForward();
        }

        private void OnSuperClicked()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null || !CanUse()) return;

            if (time.IsPlayerPaused) time.TogglePause();
            if (time.IsFastForward) time.TriggerFastForward();
            time.TriggerSuperFastForward();
        }

        private static void CancelSpeed(TimeManager time)
        {
            if (time.IsFastForward) time.TriggerFastForward();
            if (time.IsSuperFastForward) time.TriggerSuperFastForward();
        }

        private static void SetPressed(VisualElement normal, VisualElement pressed, bool isPressed)
        {
            if (normal == null || pressed == null) return;

            normal.style.display = isPressed ? DisplayStyle.None : DisplayStyle.Flex;
            pressed.style.display = isPressed ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private T Require<T>(VisualElement parent, string name) where T : VisualElement
        {
            return parent == null ? null : UIQuery.Require<T>(parent, name, nameof(TimeControlUIS));
        }
    }
}