using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // put above a screen point, translate -50% -100% to center
    public static class PanelPlacement
    {
        public static void PlaceAbove(VisualElement box, Vector2 screenPosition, float gap)
        {
            if (box == null || box.panel == null) return;

            // Screen is bottom-left origin, panels are top-left.
            Vector2 topLeftPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(box.panel, topLeftPosition);
            box.style.left = panelPosition.x;
            box.style.top = panelPosition.y - gap;
        }
    }
}
