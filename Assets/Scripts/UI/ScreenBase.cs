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
            UIDocument document = GetComponent<UIDocument>();
            document.sortingOrder = (int)UILayer.Screen;
            Root = document.rootVisualElement;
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

        protected T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? Root, name, GetType().Name);

        private void SetVisible(bool isVisible)
        {
            if (Root == null) return;

            Root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}