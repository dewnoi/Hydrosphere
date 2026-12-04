using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // HUD label that refreshes itself.
    [RequireComponent(typeof(UIDocument))]
    public abstract class HUDLabelUIS : MonoBehaviour
    {
        private UIDocument _document;
        private Label _label;

        // Cache for current string
        private string _shown;

        protected abstract string LabelName { get; }

        protected abstract string GetText();

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void Start()
        {
            VisualElement root = _document.rootVisualElement;
            if (root == null) return;

            _label = UIQuery.Require<Label>(root, LabelName, GetType().Name);

            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (_label == null) return;

            string text = GetText();
            if (text == _shown) return;

            _shown = text;
            _label.text = text;
        }
    }
}