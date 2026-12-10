using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Base for HUD scripts that sit on a UIDocument. Finds Root, sets the layer, then calls Bind / Refresh / Unbind.
    [RequireComponent(typeof(UIDocument))]
    public abstract class HudUIS : MonoBehaviour
    {
        private float _refreshTimer;

        protected VisualElement Root { get; private set; }

        // Seconds between Refresh calls (unscaled time). 0 = every frame
        protected virtual float RefreshSeconds => 0f;

        // True when the pointer must not pass through this HUD to the game (buttons, bars)
        protected virtual bool BlocksPointer => false;

        // Find own elements here, Root is ready
        protected virtual void Bind() { }

        // Unsubscribe and clear own state here
        protected virtual void Unbind() { }

        // Called every frame, or every RefreshSeconds
        protected virtual void Refresh() { }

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

            // Refresh on the first Update
            _refreshTimer = 0f;
            Bind();

            if (BlocksPointer) UIPointer.Register(Root);
        }

        protected virtual void OnDisable()
        {
            if (Root == null) return;

            if (BlocksPointer) UIPointer.Unregister(Root);

            Unbind();
            Root = null;
        }

        private void Update()
        {
            if (Root == null) return;

            if (RefreshSeconds > 0f)
            {
                _refreshTimer -= Time.unscaledDeltaTime;
                if (_refreshTimer > 0f) return;

                _refreshTimer = RefreshSeconds;
            }

            Refresh();
        }

        protected T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? Root, name, GetType().Name);
    }
}