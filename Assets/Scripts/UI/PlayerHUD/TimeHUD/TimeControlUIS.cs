using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.UI;
using Hydrosphere.Utility;

namespace Hydrosphere.Calendar
{
    // Pause / fast forward / super fast forward buttons. Only one is active at a time,
    // pressing another one cancels the current one. The pressed picture is shown while active.
    [RequireComponent(typeof(UIDocument))]
    public class TimeControlUIS : MonoBehaviour
    {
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

            _pauseButton = Require<Button>(_root, "PauseButton");
            _pausePicture = Require<Image>(_pauseButton, "PauseButtonPicture");
            _pausePressedPicture = Require<Image>(_pauseButton, "PauseButtonPressedPicture");

            _fastButton = Require<Button>(_root, "FastForwardButton");
            _fastPicture = Require<Image>(_fastButton, "FastForwardButtonPicture");
            _fastPressedPicture = Require<Image>(_fastButton, "FastForwardButtonPressedPicture");

            _superButton = Require<Button>(_root, "SuperFastForwardButton");
            _superPicture = Require<Image>(_superButton, "SuperFastForwardButtonPicture");
            _superPressedPicture = Require<Image>(_superButton, "SuperFastForwardPressedButtonPicture");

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

            SetPressed(_pausePicture, _pausePressedPicture, time.IsPlayerPaused);
            SetPressed(_fastPicture, _fastPressedPicture, time.IsFastForward);
            SetPressed(_superPicture, _superPressedPicture, time.IsSuperFastForward);
        }

        private void OnPauseClicked()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null) return;

            if (!time.IsPlayerPaused) CancelSpeed(time);
            time.TogglePause();
        }

        private void OnFastClicked()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null) return;

            if (time.IsPlayerPaused) time.TogglePause();
            if (time.IsSuperFastForward) time.TriggerSuperFastForward();
            time.TriggerFastForward();
        }

        private void OnSuperClicked()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null) return;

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