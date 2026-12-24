using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Controller
{
    /*  Parent class for Controller that participate in GameModeManager
     *  modes (PlacementController, GridTestController) which handles sub/unsub to
     *  ModeChanged.
     *  GridManager access and mouse inherit from GridInteractionController.
     */
    public abstract class ModeController : GridInteractionController
    {
        [SerializeField] private bool _devMode = false;
        protected bool DevMode => _devMode && Debug.isDebugBuild;

        protected bool _isActive;

        // the game mode which controller is turn for.
        protected abstract GameMode ActiveMode { get; }

        protected virtual void Start()
        {
            if (GameModeManager.Instance == null) return;

            GameModeManager.Instance.ModeChanged += OnGameModeChanged;

            GameModeManager.Instance.SetDevUnlocked(ActiveMode, DevMode);
        }

        // Dev Mode can be toggled during Play
        private void OnValidate()
        {
            if (!Application.isPlaying || !didStart) return;
            if (GameModeManager.Instance == null) return;

            GameModeManager.Instance.SetDevUnlocked(ActiveMode, DevMode);
        }

        protected virtual void OnDestroy()
        {
            if (GameModeManager.Instance != null)
                GameModeManager.Instance.ModeChanged -= OnGameModeChanged;
        }

        private void OnGameModeChanged(GameMode mode) => SetActive(mode == ActiveMode);

        protected virtual void SetActive(bool active)
        {
            _isActive = active;
        }
    }
}
