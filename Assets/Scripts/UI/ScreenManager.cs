using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.UI
{
    // unified manager that manage all Screen menu
    public class ScreenManager : MonoBehaviour
    {
        public static ScreenManager Instance { get; private set; }

        [SerializeField] private ScreenBase _rootScreen;

        private readonly Stack<ScreenBase> _screens = new Stack<ScreenBase>();

        public event Action<ScreenBase> ScreenChanged;

        public ScreenBase CurrentScreen => _screens.Count > 0 ? _screens.Peek() : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            Push(_rootScreen);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Push(ScreenBase screen)
        {
            if (!IsValidTarget(screen)) return;

            CurrentScreen?.Hide();
            _screens.Push(screen);
            ShowCurrent();
        }

        public void PopScreen()
        {
            if (_screens.Count <= 1) return;

            _screens.Pop().Hide();
            ShowCurrent();
        }

        public void Replace(ScreenBase screen)
        {
            if (!IsValidTarget(screen)) return;

            if (_screens.Count > 0) _screens.Pop().Hide();
            _screens.Push(screen);
            ShowCurrent();
        }

        private bool IsValidTarget(ScreenBase screen)
        {
            if (screen == null)
            {
                Debug.Log("[ScreenManager] the screen is null reference.");
                return false;
            }

            return screen != CurrentScreen;
        }

        private void ShowCurrent()
        {
            CurrentScreen.Show();
            ScreenChanged?.Invoke(CurrentScreen);
        }
    }
}
