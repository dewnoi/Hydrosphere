using UnityEngine;
using System.Collections.Generic;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewBuildableStructureData", menuName = "Hydrosphere/Buildable Structure Data")]
    public class BuildableStructureData : StructureData
    {
        public List<ResourceAmount> RequiredResource;

        [Tooltip("Game minutes to build for an average (stat 2) labor. Better builders are faster.")]
        [Min(0f)] public float BuildWorkMinutes = 60f;

        [Tooltip("Energy the whole build costs an average (stat 2) labor. Can be shared by several builders.")]
        [Min(0f)] public float BuildEnergyCost = 40f;
    }
}