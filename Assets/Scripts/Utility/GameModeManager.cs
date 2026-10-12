using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Calendar;

namespace Hydrosphere.Utility
{
    public enum GameMode
    {
        None,
        Build,
        Grid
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
            // Keys mapped in Keybinds.cs
            if (Keyboard.current == null) return;

            if (Keyboard.current[Keybinds.ToggleBuildMode].wasPressedThisFrame) ToggleMode(GameMode.Build);
            if (Keyboard.current[Keybinds.ToggleGridMode].wasPressedThisFrame) ToggleMode(GameMode.Grid);
        }

        public void ToggleMode(GameMode mode)
        {
            SetMode(CurrentMode == mode ? GameMode.None : mode);
        }

        public void SetMode(GameMode mode)
        {
            if (CurrentMode == mode) return;

            CurrentMode = mode;

            /* freeze game while any mode is active.
             * Pause goes through TimeManager so it does not overwrite other pause sources
             * (player pause, inspect pause). Switching Build -> Grid requests again, which TimeManager ignores.
             */
            if (TimeManager.Instance != null)
            {
                if (mode == GameMode.None) TimeManager.Instance.ReleasePause(this);
                else TimeManager.Instance.RequestPause(this);
            }
            else
            {
                Debug.LogWarning("[GameModeManager] No TimeManager in scene, modes will not pause time.", this);
            }

            // broadcast event to subscriber, trigger subscribe method
            ModeChanged?.Invoke(mode);
        }

        public bool IsMode(GameMode mode) => CurrentMode == mode;

        // true/false base on whether there's any mode active.
        public bool IsAnyModeActive => CurrentMode != GameMode.None;
    }
}