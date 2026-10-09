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

        // PlacementController
        public const Key RotateStructure = Key.R;
        public const Key PreviousBuildOption = Key.Digit1;
        public const Key NextBuildOption = Key.Digit2;

        // ElevationTestController (Grid mode)
        public const Key ExcavateColumn = Key.E;
        public const Key ElevateColumn = Key.R;
        public const Key GeneratePerlinArea = Key.P;

        // GridDebugRenderer
        public const Key ToggleGridOverlay = Key.G;
    }
}
