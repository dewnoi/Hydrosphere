using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hydrosphere.Utility
{
    // Readable text for a Keybinds key for UI
    public static class KeyLabel
    {
        public static string Of(Key key)
        {
            switch (key)
            {
                case Key.Escape: return "Esc";
                default:
                    string name = key.ToString();
                    return name.StartsWith("Digit") ? name.Substring(5) : name;
            }
        }

        public static string Of(MouseButton button)
        {
            switch (button)
            {
                case MouseButton.Left: return "LMB";
                case MouseButton.Right: return "RMB";
                default: return button.ToString();
            }
        }
    }
}