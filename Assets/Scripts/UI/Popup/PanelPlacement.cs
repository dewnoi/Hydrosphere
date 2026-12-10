using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public static class PanelPlacement
    {
        public static void PlaceAbove(VisualElement box, Vector2 screenPosition, float gap)
        {
            if (box == null || box.panel == null) return;

            // Screen is bottom-left origin, panels are top-left.
            Vector2 topLeftPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(box.panel, topLeftPosition);

            box.style.left = panelPosition.x - box.layout.width / 2;
            box.style.top = panelPosition.y - gap - box.layout.height;
        }
    }
}