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
        protected bool _isActive;

        // the game mode which controller is turn for.
        protected abstract GameMode ActiveMode { get; }

        protected virtual void Start()
        {
            if (GameModeManager.Instance != null)
                GameModeManager.Instance.ModeChanged += OnGameModeChanged;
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
