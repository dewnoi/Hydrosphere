using UnityEngine;
using System.Collections.Generic;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewBuildableStructureData", menuName = "Hydrosphere/Buildable Structure Data")]
    public class BuildableStructureData : StructureData
    {
        public List<ResourceAmount> RequiredResource;
    }
}