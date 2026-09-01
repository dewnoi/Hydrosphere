using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewGatherableStructureData ", menuName = "Hydrosphere/Gatherable Structure Data")]
    public class GatherableStructureData : StructureData
    {
        public ResourceType GatherType = ResourceType.Wood;
        //public TraitType requiredTrait = TraitType.Logger;

        public int MinGatherAmount = 3;
        public int MaxGatherAmount = 8;

        public int MinGathers = 2;
        public int MaxGathers = 5;
    }
}