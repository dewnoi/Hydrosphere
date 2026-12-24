using System;
using System.Collections.Generic;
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
    [DefaultExecutionOrder(-100)]
    public class GameModeManager : MonoBehaviour, IBackHandler
    {
        public static GameModeManager Instance { get; private set; }

        [Tooltip("LevelBootstrapper overwrites this with the value from LevelData, even when that is empty.")]
        [SerializeField] private GameMode[] _disabledModes = Array.Empty<GameMode>();

        private readonly HashSet<GameMode> _devUnlockedModes = new HashSet<GameMode>();

        public int EnabledModesVersion { get; private set; }

        public GameMode CurrentMode { get; private set; } = GameMode.None;
        public event Action<GameMode> ModeChanged;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            BackStack.Remove(this);
        }

        // Back (ESC) leaves active mode
        public void HandleBack()
        {
            SetMode(GameMode.None);
        }

        private void Update()
        {
            if (!IsModeEnabled(CurrentMode)) SetMode(GameMode.None);

            // Keys mapped in Keybinds.cs
            if (GameInput.IsBlocked) return;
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
            if (!IsModeEnabled(mode)) return;

            CurrentMode = mode;

            // Any active mode can be left with Back.
            if (mode == GameMode.None) BackStack.Remove(this);
            else BackStack.Push(this);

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

        public void SetDisabledModes(List<GameMode> modes)
        {
            _disabledModes = modes != null ? modes.ToArray() : Array.Empty<GameMode>();
            EnabledModesVersion++;
        }

        public void SetDevUnlocked(GameMode mode, bool unlocked)
        {
            // Editor only
            if (!Debug.isDebugBuild) return;

            bool changed = unlocked ? _devUnlockedModes.Add(mode) : _devUnlockedModes.Remove(mode);
            if (changed) EnabledModesVersion++;
        }

        public bool IsMode(GameMode mode) => CurrentMode == mode;

        public bool IsModeEnabled(GameMode mode)
        {
            if (mode == GameMode.None) return true;
            if (_devUnlockedModes.Contains(mode)) return true;
            return Array.IndexOf(_disabledModes, mode) < 0;
        }

        // true/false base on whether there's any mode active.
        public bool IsAnyModeActive => CurrentMode != GameMode.None;
    }
}