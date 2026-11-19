using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Ask is the mouse over any UI.
    public static class UIPointer
    {
        private static readonly HashSet<VisualElement> _roots = new HashSet<VisualElement>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _roots.Clear();
        }

        public static void Register(VisualElement root)
        {
            if (root != null) _roots.Add(root);
        }

        public static void Unregister(VisualElement root)
        {
            if (root != null) _roots.Remove(root);
        }

        // return true if element is under pointer
        public static bool IsOverUI(Vector2 screenPosition)
        {
            // Screen is bottom-left origin, panels are top-left.
            Vector2 topLeftPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            foreach (VisualElement root in _roots)
            {
                IPanel panel = root.panel;
                if (panel == null) continue;

                Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, topLeftPosition);
                if (panel.Pick(panelPosition) != null)
                {
                    // Debug.Log("[UI]: Your mouse is under UI now.");
                    return true;
                }
            }
            return false;
        }
    }
}