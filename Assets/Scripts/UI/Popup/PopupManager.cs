using System;
using System.Collections.Generic;
using Hydrosphere.Controller;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public enum PopupState
    {
        Hidden,
        Tooltip,
        Popup
    }

    // unified manager that manage all popup menu
    // One tooltip or popup for the whole scene.
    public class PopupManager : MonoBehaviour, IBackHandler
    {
        private const int k_MaxHits = 8;

        [SerializeField] private LayerMask _targetLayers = ~0;

        public static PopupManager Instance { get; private set; }

        [SerializeField] private TooltipView _tooltipView;

        // One view per popup view model type.
        [SerializeField] private PopupView[] _popupViews = Array.Empty<PopupView>();

        public PopupState State { get; private set; } = PopupState.Hidden;
        public IPopupTarget Target { get; private set; }

        private readonly TooltipViewModel _tooltipViewModel = new TooltipViewModel();

        private readonly Dictionary<Type, PopupView> _viewsByViewModel = new Dictionary<Type, PopupView>();
        private PopupView _activeView;

        private readonly Collider2D[] _hits = new Collider2D[k_MaxHits];
        private ContactFilter2D _filter;

        private readonly List<IPanel> _panels = new List<IPanel>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _filter = ContactFilter2D.noFilter;
            _filter.SetLayerMask(_targetLayers);

            foreach (PopupView view in _popupViews)
            {
                if (view == null) continue;
                if (_viewsByViewModel.ContainsKey(view.ViewModelType))
                {
                    Debug.LogError($"[PopupManager] Two popup views for {view.ViewModelType.Name}");
                    continue;
                }
                _viewsByViewModel.Add(view.ViewModelType, view);
            }
        }

        private void Start()
        {
            if (_tooltipView == null) Debug.LogError("[PopupManager] TooltipView is not assigned.");

            foreach (UIDocument document in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                IPanel panel = document.rootVisualElement?.panel;
                if (panel != null && !_panels.Contains(panel)) _panels.Add(panel);
            }
        }

        private void OnDestroy()
        {
            BackStack.Remove(this);
            if (Instance == this) Instance = null;
        }

        public void HandleBack()
        {
            Close();
        }

        // call this when being destroyed
        public static void Release(IPopupTarget target)
        {
            if (Instance != null && Instance.Target == target) Instance.SetState(PopupState.Hidden, null);
        }

        public void Close()
        {
            SetState(PopupState.Hidden, null);
        }

        private void Update()
        {
            // close it when blocked
            if (TilePickerController.IsInteractionBlocked || Mouse.current == null)
            {
                Close();
                return;
            }

            Vector2 mousePosition = Mouse.current.position.ReadValue();
            bool isOverUI = IsPointerOverUI(mousePosition);

            // check hitting
            IPopupTarget hovered = isOverUI ? null : FindTargetUnderMouse(mousePosition);
            bool leftClicked = Mouse.current.leftButton.wasPressedThisFrame;

            switch (State)
            {
                case PopupState.Hidden:

                case PopupState.Tooltip:
                    if (hovered == null) Close();
                    else if (leftClicked && hovered.HasPopup) SetState(PopupState.Popup, hovered);
                    else SetState(PopupState.Tooltip, hovered);
                    break;

                case PopupState.Popup:
                    // disable tooltips
                    if (!leftClicked || isOverUI) break;
                    // tooltip only target is consider not exist
                    if (hovered == null || !hovered.HasPopup) Close();
                    else SetState(PopupState.Popup, hovered);
                    break;
            }
        }

        // LateUpdate, so the box follows the camera after it moved this frame.
        private void LateUpdate()
        {
            if (State == PopupState.Hidden) return;

            Camera camera = Camera.main;
            if (camera == null) return;

            Vector2 screenPosition = camera.WorldToScreenPoint(Target.AnchorWorldPosition);

            if (State == PopupState.Tooltip && _tooltipView != null)
            {
                _tooltipViewModel.ClearText();
                Target.FillTooltip(_tooltipViewModel);
                _tooltipView.Show(_tooltipViewModel, screenPosition);
            }
            else if (State == PopupState.Popup && _activeView != null)
            {
                _activeView.Show(Target.GetPopup(), screenPosition);
            }
        }

        private void SetState(PopupState state, IPopupTarget target)
        {
            if (state == State && target == Target) return;

            IPopupTarget previous = Target;
            State = state;
            Target = target;
            // only when the target changes
            if (previous != Target)
            {
                previous?.OnPopupHidden();
                Target?.OnPopupShown();
            }

            if (State == PopupState.Popup) BackStack.Push(this);
            else BackStack.Remove(this);

            if (State != PopupState.Tooltip && _tooltipView != null) _tooltipView.Hide();
            SwitchPopupView(State == PopupState.Popup ? FindView(Target) : null);
        }

        // only one can active and set active view type
        private void SwitchPopupView(PopupView view)
        {
            if (view == _activeView) return;
            if (_activeView != null) _activeView.Hide();
            _activeView = view;
        }

        private PopupView FindView(IPopupTarget target)
        {
            PopupViewModel viewModel = target.GetPopup();
            if (viewModel == null)
            {
                Debug.LogError("[PopupManager] GetPopup returned null.");
                return null;
            }

            if (_viewsByViewModel.TryGetValue(viewModel.GetType(), out PopupView view)) return view;

            Debug.LogError($"[PopupManager] No popup view registered for {viewModel.GetType().Name}.");
            return null;
        }

        // ret True if element is under pointer (pickingMode ignore and hidden screen will not be count)
        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            // Screen is bottom-left origin, panels are top-left.
            Vector2 topLeftPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            foreach (IPanel panel in _panels)
            {
                Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, topLeftPosition);
                if (panel.Pick(panelPosition) != null) return true;
            }
            return false;
        }

        // Find target with IPopupTarget
        private IPopupTarget FindTargetUnderMouse(Vector2 screenPosition)
        {
            Camera camera = Camera.main;
            if (camera == null) return null;

            Vector2 worldPoint = camera.ScreenToWorldPoint(screenPosition);
            int count = Physics2D.OverlapPoint(worldPoint, _filter, _hits);

            for (int i = 0; i < count; i++)
            {
                IPopupTarget target = _hits[i].GetComponentInParent<IPopupTarget>();
                if (target != null) return target;
            }
            return null;
        }
    }
}
