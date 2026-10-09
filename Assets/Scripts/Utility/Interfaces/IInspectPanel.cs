using UnityEngine;

namespace Hydrosphere.Utility
{
    /* Interface for status panel that WILL be shown in InspectMode.
     * Each system (e.g. Weather and Rain) owns their own panel next to its manager.
     * Adding new one just writing a class and registering it in InspectController.
     * So much easier to scale.
     */
    public interface IInspectPanel
    {
        // If the manager does not exist, UnAvailable, InspectMode does not show this.
        bool IsAvailable { get; }

        // Number of label line of GUI
        int LineCount { get; }

        // Contract Method, draw here.
        void Draw(Rect area);
    }
}
