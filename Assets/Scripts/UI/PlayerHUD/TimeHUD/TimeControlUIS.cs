using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.Calendar;
using Hydrosphere.Utility;

namespace Hydrosphere.UI
{
    // Pause / fast forward / super fast forward buttons.
    public class TimeControlUIS : HudUIS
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

        private Button _pauseButton;
        private Image _pausePicture;
        private Image _pausePressedPicture;

        private Button _fastButton;
        private Image _fastPicture;
        private Image _fastPressedPicture;

        private Button _superButton;
        private Image _superPicture;
        private Image _superPressedPicture;

        protected override bool BlocksPointer => true;

        protected override void Bind()
        {
            _pauseButton = Require<Button>(k_PauseButtonName);
            _pausePicture = Require<Image>(k_PausePictureName, _pauseButton);
            _pausePressedPicture = Require<Image>(k_PausePressedPictureName, _pauseButton);

            _fastButton = Require<Button>(k_FastButtonName);
            _fastPicture = Require<Image>(k_FastPictureName, _fastButton);
            _fastPressedPicture = Require<Image>(k_FastPressedPictureName, _fastButton);

            _superButton = Require<Button>(k_SuperButtonName);
            _superPicture = Require<Image>(k_SuperPictureName, _superButton);
            _superPressedPicture = Require<Image>(k_SuperPressedPictureName, _superButton);

            if (_pauseButton != null) _pauseButton.clicked += OnPauseClicked;
            if (_fastButton != null) _fastButton.clicked += OnFastClicked;
            if (_superButton != null) _superButton.clicked += OnSuperClicked;
        }

        protected override void Unbind()
        {
            if (_pauseButton != null) _pauseButton.clicked -= OnPauseClicked;
            if (_fastButton != null) _fastButton.clicked -= OnFastClicked;
            if (_superButton != null) _superButton.clicked -= OnSuperClicked;
        }

        protected override void Refresh()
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
    }
}