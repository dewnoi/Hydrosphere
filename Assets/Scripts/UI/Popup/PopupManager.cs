using System;
using System.Collections.Generic;
using Hydrosphere.Controller;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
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

        private readonly List<IPopupStatusSource> _statusSources = new List<IPopupStatusSource>();
        private ContactFilter2D _filter;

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
                UIPointer.Register(document.rootVisualElement);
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
            bool isOverUI = UIPointer.IsOverUI(mousePosition);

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
                AddStatusLines(Target, _tooltipViewModel);
                _tooltipView.Show(_tooltipViewModel, screenPosition);
            }
            else if (State == PopupState.Popup && _activeView != null)
            {
                PopupViewModel viewModel = Target.GetPopup();
                AddStatusLines(Target, viewModel);
                _activeView.Show(viewModel, screenPosition);
            }
        }

        // Lines from other components on the same GameObject
        private void AddStatusLines(IPopupTarget target, TextBlockViewModel viewModel)
        {
            if (viewModel == null || !(target is Component component) || component == null) return;

            component.GetComponents(_statusSources);

            for (int i = 0; i < _statusSources.Count; i++)
                _statusSources[i].AddStatusLines(viewModel);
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

        // Find target with IPopupTarget
        private IPopupTarget FindTargetUnderMouse(Vector2 screenPosition)
        {
            Camera camera = Camera.main;
            if (camera == null) return null;

            Vector2 worldPoint = camera.ScreenToWorldPoint(screenPosition);
            int count = Physics2D.OverlapPoint(worldPoint, _filter, _hits);

            // Overlapping hits: take the one drawn in front
            IPopupTarget best = null;
            DrawKey bestKey = default;

            for (int i = 0; i < count; i++)
            {
                IPopupTarget target = _hits[i].GetComponentInParent<IPopupTarget>();
                if (target == null) continue;

                DrawKey key = GetDrawKey(_hits[i]);
                if (best == null || key.IsInFrontOf(bestKey))
                {
                    best = target;
                    bestKey = key;
                }
            }
            return best;
        }

        private readonly struct DrawKey
        {
            private readonly int _layer;
            private readonly int _order;
            private readonly float _depth;

            public DrawKey(int layer, int order, float depth)
            {
                _layer = layer;
                _order = order;
                _depth = depth;
            }

            public bool IsInFrontOf(DrawKey other)
            {
                if (_layer != other._layer) return _layer > other._layer;
                if (_order != other._order) return _order > other._order;
                return _depth < other._depth;
            }
        }

        private static DrawKey GetDrawKey(Collider2D hit)
        {
            // Labor sorts as a group from its root, structures from their own renderer pivot
            SortingGroup group = hit.GetComponentInParent<SortingGroup>();
            if (group != null)
                return new DrawKey(SortingLayer.GetLayerValueFromID(group.sortingLayerID), group.sortingOrder, SortDepth(group.transform.position));

            Renderer renderer = hit.GetComponentInParent<Renderer>();
            if (renderer != null)
                return new DrawKey(SortingLayer.GetLayerValueFromID(renderer.sortingLayerID), renderer.sortingOrder, SortDepth(renderer.transform.position));

            return new DrawKey(0, 0, SortDepth(hit.transform.position));
        }

        private static float SortDepth(Vector3 position) => Vector3.Dot(position, GraphicsSettings.transparencySortAxis);
    }
}