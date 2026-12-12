using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // shared tooltip, knows nothing about game data, only TooltipViewModel.
    [RequireComponent(typeof(UIDocument))]
    public class TooltipView : MonoBehaviour
    {
        private const string k_TooltipName = "Tooltip";
        private const string k_HeadName = "Head";
        private const string k_LinesName = "Lines";

        [SerializeField] private float _gapAboveAnchor = 45f;

        private VisualElement _tooltip;
        private TextBlockView _text;
        private Vector2 _lastScreenPosition;

        private void OnEnable()
        {
            UIDocument document = GetComponent<UIDocument>();
            document.sortingOrder = (int)UILayer.InGamePopup;
            VisualElement root = document.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[TooltipView] rootVisualElement is null");
                return;
            }

            _tooltip = UIQuery.Require<VisualElement>(root, k_TooltipName, nameof(TooltipView));
            _text = new TextBlockView(
                UIQuery.Require<Label>(root, k_HeadName, nameof(TooltipView)),
                UIQuery.Require<VisualElement>(root, k_LinesName, nameof(TooltipView))
                );
            _tooltip?.RegisterCallback<GeometryChangedEvent>(OnTooltipResized);

            Hide();
        }

        private void OnDisable()
        {
            _tooltip?.UnregisterCallback<GeometryChangedEvent>(OnTooltipResized);
        }

        private void OnTooltipResized(GeometryChangedEvent evt)
            => PanelPlacement.PlaceAbove(_tooltip, _lastScreenPosition, _gapAboveAnchor);

        public void Show(TooltipViewModel viewModel, Vector2 screenPosition)
        {
            if (_tooltip == null)
            {
                Debug.LogWarning($"[TooltipView] Unable to Show (Tooltip is missing)");
                return;
            }

            _text.Show(viewModel);
            _lastScreenPosition = screenPosition;
            PanelPlacement.PlaceAbove(_tooltip, screenPosition, _gapAboveAnchor);
            _tooltip.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (_tooltip == null)
            {
                Debug.LogWarning("[TooltipView] Unable to Hide (Tooltip is missing)");
                return;
            }

            _tooltip.style.display = DisplayStyle.None;
        }
    }
}
