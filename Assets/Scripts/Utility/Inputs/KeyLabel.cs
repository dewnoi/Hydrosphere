using UnityEngine.InputSystem;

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
    }
}