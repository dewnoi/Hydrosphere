using UnityEngine;
using System.Collections.Generic;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    [CreateAssetMenu(fileName = "NewBuildableStructureData", menuName = "WaterCity/Buildable Structure Data")]
    public class BuildableStructureData : StructureData
    {
        public List<ResourceAmount> RequiredResource;
    }
}