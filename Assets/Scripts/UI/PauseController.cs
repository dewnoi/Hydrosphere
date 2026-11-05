using Hydrosphere.Calendar;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.UI
{
    public class PauseController : MonoBehaviour
    {
        [SerializeField] private ScreenManager _screenManager = null;

        private bool _isPaused;

        private void OnEnable()
        {
            if (_screenManager == null)
            {
                Debug.LogError("[PauseController] Screen Manager reference is missing.");
                return;
            }

            _screenManager.ScreenChanged += OnScreenChanged;
        }

        private void OnDisable()
        {
            if (_screenManager != null) _screenManager.ScreenChanged -= OnScreenChanged;

            // just in case so Input not stay blocked.
            SetPaused(false);
        }

        private void OnScreenChanged(ScreenBase currentScreen)
        {
            SetPaused(currentScreen != null);
        }

        private void SetPaused(bool paused)
        {
            if (_isPaused == paused) return;
            _isPaused = paused;

            if (paused) GameInput.Block(this);
            else GameInput.Unblock(this);

            // Hard pause so Inspect cannot keep time running.
            if (TimeManager.Instance != null)
            {
                if (paused) TimeManager.Instance.RequestHardPause(this);
                else TimeManager.Instance.ReleaseHardPause(this);
            }
        }
    }
}
