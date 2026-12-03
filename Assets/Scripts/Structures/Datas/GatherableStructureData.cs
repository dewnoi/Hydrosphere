using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewGatherableStructureData ", menuName = "Hydrosphere/Gatherable Structure Data")]
    public class GatherableStructureData : StructureData
    {
        public ResourceType GatherType = ResourceType.Wood;
        public JobType RequiredJob = JobType.Gather;

        public int MinGatherAmount = 3;
        public int MaxGatherAmount = 8;

        public int MinGathers = 2;
        public int MaxGathers = 5;

        [Tooltip("Game minutes one gather takes for an average (stat 2) labor. Better labor is faster.")]
        public float GatherWorkMinutes = 10f;

        [Tooltip("Energy one gather costs an average (stat 2) labor. Better labor spends less.")]
        public float GatherEnergyCost = 10f;
    }
}