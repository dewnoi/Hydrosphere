using UnityEngine;

namespace Hydrosphere.UI
{
    // marks something as something that can have a tooltip and popup.
    // require Collider2D, and must call PopupManager.Release(this) OnDestroy.
    public interface IPopupTarget
    {
        // world point the tooltip and popup sit above.
        Vector3 AnchorWorldPosition { get; }

        // called every frame while the tooltip shows
        void FillTooltip(TooltipViewModel tooltip);

        // flag has/does not have Popup
        bool HasPopup { get; }

        // called every frame while the popup is open
        PopupViewModel GetPopup();

        // called once when this target tooltip or popup first shows (not again on tooltip to popup)
        void OnPopupShown();

        // called once when this target tooltip or popup goes away for cleanup
        void OnPopupHidden();
    }
}
