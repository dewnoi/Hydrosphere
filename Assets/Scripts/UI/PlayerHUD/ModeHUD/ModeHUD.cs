using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    //  Base class of HUD for GameMode.
    [RequireComponent(typeof(UIDocument))]
    public abstract class ModeHUD : MonoBehaviour
    {
        private const string k_CloseButtonName = "CloseBtn";

        private Button _closeButton;

        // The mode HUD is for
        protected abstract GameMode Mode { get; }

        // Name of the element in uxml
        protected abstract string MenuName { get; }

        protected VisualElement Root { get; private set; }
        protected VisualElement Menu { get; private set; }
        protected GameModeManager Modes { get; private set; }
        protected bool IsMenuVisible { get; private set; }

        // Find own elements here
        protected virtual void OnHudEnabled() { }

        // Unsubscribe and clear own state here
        protected virtual void OnHudDisabled() { }

        // Called every frame
        protected virtual void OnHudUpdate() { }

        protected virtual void OnMenuVisibilityChanged(bool isVisible) { }

        protected virtual void OnEnable()
        {
            UIDocument document = GetComponent<UIDocument>();
            document.sortingOrder = (int)UILayer.HUD;
            Root = document.rootVisualElement;
            if (Root == null)
            {
                Debug.LogError($"[{GetType().Name}] rootVisualElement is null");
                return;
            }

            Menu = Require<VisualElement>(MenuName);
            _closeButton = Require<Button>(k_CloseButtonName);

            // Close
            if (_closeButton != null)
            {
                _closeButton.focusable = false;
                _closeButton.clicked += OnCloseClicked;
            }

            OnHudEnabled();
            ShowMenu(false);

            UIPointer.Register(Root);
        }

        protected virtual void OnDisable()
        {
            if (Root == null) return;

            if (_closeButton != null) _closeButton.clicked -= OnCloseClicked;
            if (Modes != null) Modes.ModeChanged -= OnModeChanged;
            Modes = null;

            OnHudDisabled();

            UIPointer.Unregister(Root);

            IsMenuVisible = false;
            Menu = null;
            _closeButton = null;
            Root = null;
        }

        protected virtual void Update()
        {
            if (Root == null) return;

            TryBindModes();
            OnHudUpdate();

            // Screens block input then HUD must not clickable
            Root.style.display = GameInput.IsBlocked ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // Try bind GameModeManager
        private void TryBindModes()
        {
            if (Modes != null || GameModeManager.Instance == null) return;

            Modes = GameModeManager.Instance;
            Modes.ModeChanged += OnModeChanged;
            OnModeChanged(Modes.CurrentMode);
        }

        private void OnCloseClicked()
        {
            if (Modes != null) Modes.SetMode(GameMode.None);
        }

        private void OnModeChanged(GameMode mode)
        {
            ShowMenu(mode == Mode);
        }

        private void ShowMenu(bool isVisible)
        {
            IsMenuVisible = isVisible;
            if (Menu != null) Menu.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

            OnMenuVisibilityChanged(isVisible);
        }

        protected T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? Root, name, GetType().Name);
    }
}