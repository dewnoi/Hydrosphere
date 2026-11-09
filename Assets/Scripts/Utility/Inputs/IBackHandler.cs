namespace Hydrosphere.Utility
{
    // anything that can leave with Back key
    public interface IBackHandler
    {
        // close state must call BackStack.Remove inside.
        void HandleBack();
    }
}
