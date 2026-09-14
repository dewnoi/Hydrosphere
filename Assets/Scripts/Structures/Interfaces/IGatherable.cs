using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public interface IGatherable
    {
        ResourceType GatherType { get; }
        int GatherAmount { get; }
        JobType RequiredJob { get; }

        void OnGathered();
    }
}