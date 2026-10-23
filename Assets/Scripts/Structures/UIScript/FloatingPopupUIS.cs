using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Structures
{
    // Parent Class for Popup UI window used inside Structure.
    [RequireComponent(typeof(UIDocument))]
    public abstract class FloatingPopupUIS : MonoBehaviour
    {
        private const float k_GapAboveTarget = 45f;

        protected UIDocument Document { get; private set; }
        protected VisualElement Panel { get; private set; }

        private Label _head;
        private Label _line1;
        private Label _line2;
        private VisualElement _root;

        protected virtual void Awake()
        {
            Document = GetComponent<UIDocument>();
            _root = Document.rootVisualElement;

            Panel = RequireElement<VisualElement>("panel");
            _head = RequireElement<Label>("Head");
            _line1 = RequireElement<Label>("Line1");
            _line2 = RequireElement<Label>("Line2");
        }

        // Since Q< > doesnt log back or report when it query nothing (after renamed visualelement in UXML for example)
        protected T RequireElement<T>(string name) where T : VisualElement
        {
            if (_root == null)
            {
                Debug.Log($"[{GetType().Name}] rootVisualElement is null");
                return null;
            }

            T element = _root.Q<T>(name);
            if (element == null)
            {
                Debug.Log($"[{GetType().Name}] Missing UI element '{name}' of type {typeof(T).Name}");
                return null;
            }

            Debug.Log($"[{GetType().Name}] Successfuly get UI element '{name}' of type {typeof(T).Name}");
            return element;
        }

        public void Hide()
        {
            Panel.style.display = DisplayStyle.None;
        }

        // is this point inside the popup
        public bool ContainsScreenPoint(Vector2 screenPoint)
        {
            if (Panel.resolvedStyle.display == DisplayStyle.None || Panel.panel == null) return false;

            return Panel.worldBound.Contains(ScreenToPanel(screenPoint));
        }

        // Sets the three shared text lines, repositions, then shows the panel.
        protected void Show(Vector2 screenPosition, string head, string line1, string line2)
        {
            _head.text = head;
            _line1.text = line1;
            _line2.text = line2;

            Reposition(screenPosition);
            Panel.style.display = DisplayStyle.Flex;
        }

        // screen pixels (bottom-left origin) to panel units (top-left origin).
        protected Vector2 ScreenToPanel(Vector2 screenPosition)
        {
            Vector2 topLeftOrigin = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return RuntimePanelUtils.ScreenToPanel(Panel.panel, topLeftOrigin);
        }

        // .center-panel translate(-50%, -100%)
        private void Reposition(Vector2 screenPosition)
        {
            if (Panel.panel == null) return;

            Vector2 panelPosition = ScreenToPanel(screenPosition);
            Panel.style.left = panelPosition.x;
            Panel.style.top = panelPosition.y - k_GapAboveTarget;
        }
    }
}
