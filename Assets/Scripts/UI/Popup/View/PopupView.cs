using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Base for popup view. One view per PopupViewModel type, registered on PopupManager.
    [RequireComponent(typeof(UIDocument))]
    public abstract class PopupView : MonoBehaviour
    {
        private const string k_PopupName = "Popup";
        private const string k_HeadName = "Head";
        private const string k_LinesName = "Lines";

        [SerializeField] private float _gapAboveAnchor = 45f;

        private VisualElement _popup;
        private TextBlockView _text;
        private Vector2 _lastScreenPosition;

        public abstract Type ViewModelType { get; }

        protected VisualElement Root { get; private set; }

        protected virtual void OnEnable()
        {
            UIDocument document = GetComponent<UIDocument>();
            document.sortingOrder = (int)UILayer.InGamePopup;
            Root = document.rootVisualElement;
            if (Root == null)
            {
                Debug.LogError($"[{GetType().Name}] rootVisualElement is null");
                return;
            }

            _popup = Require<VisualElement>(k_PopupName);
            _text = new TextBlockView(Require<Label>(k_HeadName), Require<VisualElement>(k_LinesName));
            _popup?.RegisterCallback<GeometryChangedEvent>(OnPopupResized);

            Bind();
            Hide();
        }

        protected virtual void OnDisable()
        {
            _popup?.UnregisterCallback<GeometryChangedEvent>(OnPopupResized);
            if (Root != null) Unbind();
        }

        private void OnPopupResized(GeometryChangedEvent evt)
            => PanelPlacement.PlaceAbove(_popup, _lastScreenPosition, _gapAboveAnchor);

        public void Show(PopupViewModel viewModel, Vector2 screenPosition)
        {
            if (_popup == null) return;

            _text.Show(viewModel);
            Refresh(viewModel);
            _lastScreenPosition = screenPosition;
            PanelPlacement.PlaceAbove(_popup, screenPosition, _gapAboveAnchor);
            _popup.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (_popup != null) _popup.style.display = DisplayStyle.None;
        }

        protected T Require<T>(string name) where T : VisualElement
            => UIQuery.Require<T>(Root, name, GetType().Name);

        protected abstract void Bind();
        protected abstract void Unbind();

        protected abstract void Refresh(PopupViewModel viewModel);
    }

    // Typed base so a view gets its own view model type without cast
    public abstract class PopupView<TViewModel> : PopupView where TViewModel : PopupViewModel
    {
        public override Type ViewModelType => typeof(TViewModel);

        protected TViewModel ViewModel { get; private set; }

        protected sealed override void Refresh(PopupViewModel viewModel)
        {
            ViewModel = (TViewModel)viewModel;
            OnRefresh(ViewModel);
        }

        protected abstract void OnRefresh(TViewModel viewModel);
    }
}
