using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Utility;

namespace Hydrosphere.Controller
{
    public class GridAreaStyleSwitcher : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            GridAreaOverlay.Style = GridAreaStyle.TopFace;
            DontDestroyOnLoad(new GameObject(nameof(GridAreaStyleSwitcher), typeof(GridAreaStyleSwitcher)));
        }

        private void Update()
        {
            if (GameInput.IsBlocked || Keyboard.current == null) return;
            if (!Keyboard.current[Keybinds.NextAreaStyle].wasPressedThisFrame) return;

            GridAreaOverlay.Style = (GridAreaStyle)(((int)GridAreaOverlay.Style + 1) % 4);
        }
    }
}
