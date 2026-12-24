using System.Reflection;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hydrosphere.Utility
{
    /* Every keyboard shortcut in one place
     */
    public static class Keybinds
    {
        // GameModeManager
        public const Key ToggleBuildMode = Key.B;
        public const Key ToggleGridMode = Key.T;

        // InspectController
        public const Key ToggleInspectMode = Key.I;
        public const Key ToggleShowAllCells = Key.A;
        public const Key ToggleTimeScale = Key.Space;
        public const Key ToggleCheckInfiltrationMode = Key.O;
        public const Key ToggleAddMoistureMode = Key.P;
        public const Key ToggleReduceWaterMode = Key.K;

        // PlacementController
        public const Key RotateStructure = Key.R;
        public const Key PreviousBuildOption = Key.Digit1;
        public const Key NextBuildOption = Key.Digit2;

        // Mouse buttons
        public const MouseButton PrimaryAction = MouseButton.Left;
        public const MouseButton SecondaryAction = MouseButton.Right;

        // LaborManager
        public const Key ToggleNightShift = Key.N;

        // GridDebugRenderer
        public const Key ToggleGridOverlay = Key.G;

        // GridAreaStyleSwitcher (temporary)
        public const Key NextAreaStyle = Key.V;

        // Place Holder
        public const Key DialogueNext = Key.Space;

        // BackStack (cancel pick, leave mode, close menu, open pause)
        public const Key Back = Key.Escape;

        // Finds a key by its name
        public static bool TryGetKey(string name, out Key key)
        {
            FieldInfo field = string.IsNullOrEmpty(name)
                ? null
                : typeof(Keybinds).GetField(name, BindingFlags.Public | BindingFlags.Static);

            if (field == null || field.FieldType != typeof(Key))
            {
                key = Key.None;
                return false;
            }

            key = (Key)field.GetValue(null);
            return true;
        }
    }
}