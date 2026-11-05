using System;
using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.UI
{
    // unified manager that manage all Screen menu
    public class ScreenManager : MonoBehaviour, IBackHandler
    {
        public static ScreenManager Instance { get; private set; }

        // rootScreen is optional, with it stack never empty(MainMenu case). without it stack can be empty (Pause case)
        [SerializeField] private ScreenBase _rootScreen;

        private readonly Stack<ScreenBase> _screens = new Stack<ScreenBase>();

        public event Action<ScreenBase> ScreenChanged;

        public ScreenBase CurrentScreen => _screens.Count > 0 ? _screens.Peek() : null;

        // case Pause doesnot have rootScreen
        private int MinimumCount => _rootScreen != null ? 1 : 0;

        // In BackStack only while PopScreen would do something.
        private bool _isInBackStack;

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
            if (_rootScreen != null) Push(_rootScreen);
        }

        private void OnDestroy()
        {
            BackStack.Remove(this);
            if (Instance == this) Instance = null;
        }

        public void HandleBack()
        {
            PopScreen();
        }

        public void Push(ScreenBase screen)
        {
            if (!IsValidTarget(screen)) return;

            // ? skip Unity destroyed object check
            if (CurrentScreen != null) CurrentScreen.Hide();
            _screens.Push(screen);
            ShowCurrent();
        }

        public void PopScreen()
        {
            if (_screens.Count <= MinimumCount) return;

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
                Debug.LogError("[ScreenManager] the screen is null reference.");
                return false;
            }

            return screen != CurrentScreen;
        }

        private void ShowCurrent()
        {
            if (CurrentScreen != null) CurrentScreen.Show();
            UpdateBackStack();
            ScreenChanged?.Invoke(CurrentScreen);
        }

        private void UpdateBackStack()
        {
            bool canGoBack = _screens.Count > MinimumCount;
            // return if not on change
            if (canGoBack == _isInBackStack) return;

            _isInBackStack = canGoBack;
            if (canGoBack) BackStack.Push(this);
            else BackStack.Remove(this);
        }
    }
}
