using System;
using Hydrosphere.Calendar;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class WindowUI : MonoBehaviour, IBackHandler
    {
        private const string k_CloseButtonName = "CloseBtn";

        private Button _closeButton;

        protected abstract string WindowName { get; }

        // Is closing allowed by close button (false for forced windows)
        protected virtual bool CanClose => true;

        protected VisualElement Root { get; private set; }
        protected VisualElement Window { get; private set; }
        public bool IsOpen { get; private set; }

        public event Action Opened;
        public event Action Closed;

        protected virtual void OnWindowEnabled() { }

        protected virtual void OnWindowDisabled() { }

        protected virtual void OnWindowUpdate() { }

        protected virtual void OnWindowOpened() { }

        protected virtual void OnWindowClosed() { }

        protected virtual void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement;
            if (Root == null)
            {
                Debug.LogError($"[{GetType().Name}] rootVisualElement is null");
                return;
            }

            Window = Require<VisualElement>(WindowName);
            if (CanClose) _closeButton = Require<Button>(k_CloseButtonName);

            if (_closeButton != null)
            {
                _closeButton.focusable = false;
                _closeButton.clicked += OnCloseClicked;
                _closeButton.style.display = CanClose ? DisplayStyle.Flex : DisplayStyle.None;
            }

            OnWindowEnabled();
            SetVisible(false);

            UIPointer.Register(Root);
        }

        protected virtual void OnDisable()
        {
            if (Root == null) return;

            // Release pause, block, and BackStack
            if (IsOpen) Close();

            if (_closeButton != null) _closeButton.clicked -= OnCloseClicked;

            OnWindowDisabled();

            UIPointer.Unregister(Root);

            Window = null;
            _closeButton = null;
            Root = null;

        }

        protected virtual void Update()
        {
            if (Root == null || !IsOpen) return;
            OnWindowUpdate();
        }

        public void Open()
        {
            if (Root == null || IsOpen) return;

            IsOpen = true;

            OnWindowOpened();
            SetVisible(true);
            Opened?.Invoke();

            // Block input and times
            if (TimeManager.Instance != null) TimeManager.Instance.RequestPause(this);
            GameInput.Block(this);
            BackStack.Push(this);
        }

        public virtual void HandleBack()
        {
            if (CanClose) Close();
        }

        public void Close()
        {
            if (Root == null || !IsOpen) return;

            IsOpen = false;

            SetVisible(false);
            OnWindowClosed();
            Closed?.Invoke();

            if (TimeManager.Instance != null) TimeManager.Instance.ReleasePause(this);
            GameInput.Unblock(this);
            BackStack.Remove(this);
        }

        private void OnCloseClicked()
        {
            if (CanClose) Close();
        }

        private void SetVisible(bool isVisible)
        {
            if (Window != null)
                Window.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        protected T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? Root, name, GetType().Name);

    }

    //  Window which is filled with data before showing.
    public abstract class WindowUI<TData> : WindowUI
    {
        protected TData Data { get; private set; }

        // Fill your labels/images from data here
        protected abstract void OnDataSet(TData data);

        public void Show(TData data)
        {
            Data = data;
            if (Root != null) OnDataSet(data);
            Open();
        }
    }

}