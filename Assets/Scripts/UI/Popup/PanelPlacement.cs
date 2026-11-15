using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Puts the box's top-left corner at a screen point,
    // Then .hs-floating translates it -50% -100%, so the box ends up centred above that point.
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
