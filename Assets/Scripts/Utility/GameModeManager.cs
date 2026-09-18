using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Utility
{
    public enum GameMode
    {
        None,
        Build,
        GridTest
    }

    /*  hotkey-to-mode mapping
     *  instead of polling in update, Tools subscribe to this Object
     */
    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        public GameMode CurrentMode { get; private set; } = GameMode.None;
        public event Action<GameMode> ModeChanged;

        // auto-creates itself on scene load
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (Instance == null)
                new GameObject("GameModeManager").AddComponent<GameModeManager>();
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            /* Assign hot-key here
             * B : Building mode (PlacementController)
             * T : Tile mode (GridTestController)
             */
            if (Keyboard.current == null) return;

            if (Keyboard.current.bKey.wasPressedThisFrame) ToggleMode(GameMode.Build);
            if (Keyboard.current.tKey.wasPressedThisFrame) ToggleMode(GameMode.GridTest);
        }

        public void ToggleMode(GameMode mode)
        {
            SetMode(CurrentMode == mode ? GameMode.None : mode);
        }

        public void SetMode(GameMode mode)
        {
            if (CurrentMode == mode) return;

            CurrentMode = mode;

            /* freeze game while any mode is active. Update() still runs regardless of timeScale but scale it to 0f resulted freezed-like for
             * time-scaled waits and delta-time math
             */
            Time.timeScale = mode == GameMode.None ? 1f : 0f;

            // broadcast event to subscriber, trigger subscribe method
            ModeChanged?.Invoke(mode);
        }

        public bool IsMode(GameMode mode) => CurrentMode == mode;

        // true/false base on whether there's any mode active.
        public bool IsAnyModeActive => CurrentMode != GameMode.None;
    }
}
