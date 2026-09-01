using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public interface IGatherable
    {
        ResourceType GatherType { get; }
        int GatherAmount { get; }

        //TraitType RequiredTrait { get; }

        //void OnGathered(int gatherPower);

        void OnGathered();
    }
}