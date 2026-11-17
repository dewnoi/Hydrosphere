using UnityEngine.InputSystem;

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

        // GridDebugRenderer
        public const Key ToggleGridOverlay = Key.G;

        // Place Holder
        public const Key DialogueNext = Key.Space;

        // BackStack (cancel pick, leave mode, close menu, open pause)
        public const Key Back = Key.Escape;
    }
}