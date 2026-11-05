using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Parent for UI that Screen-type
    [RequireComponent(typeof(UIDocument))]
    public abstract class ScreenBase : MonoBehaviour
    {
        protected VisualElement Root { get; private set; }

        protected virtual void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement;
            if (Root == null)
            {
                Debug.LogError($"[{GetType().Name}] rootVisualElement is null");
                return;
            }

            SetVisible(false);
            Bind();
        }

        protected virtual void OnDisable()
        {
            if (Root != null) Unbind();
        }

        public void Show()
        {
            SetVisible(true);
            OnShow();
        }

        public void Hide()
        {
            SetVisible(false);
            OnHide();
        }

        protected abstract void Bind();
        protected abstract void Unbind();

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }

        // Since Q< > doesnt log back or report when it query nothing (after renamed visualelement in UXML for example)
        protected T RequireElement<T>(string name, VisualElement parent = null) where T : VisualElement
        {
            VisualElement searchRoot = parent ?? Root;

            if (searchRoot == null)
            {
                Debug.LogError($"[{GetType().Name}] rootVisualElement is null");
                return null;
            }

            T element = searchRoot.Q<T>(name);
            if (element == null)
            {
                Debug.LogError($"[{GetType().Name}] Missing UI element '{name}' of type {typeof(T).Name}");
                return null;
            }

            return element;
        }

        private void SetVisible(bool isVisible)
        {
            if (Root == null) return;

            Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
