using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.UI
{
    // Only real reader of Back (ESC)
    // The last opened thing closes first
    public class BackInputController : MonoBehaviour
    {
        // Optional. in case for Pause.
        [SerializeField] private ScreenBase _fallbackScreen = null;

        private void Update()
        {
            if (Keyboard.current == null) return;
            if (!Keyboard.current[Keybinds.Back].wasPressedThisFrame) return;

            if (BackStack.TryHandleBack()) return;

            if (_fallbackScreen != null && ScreenManager.Instance != null)
                ScreenManager.Instance.Push(_fallbackScreen);
        }
    }
}
