using UnityEngine;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    [CreateAssetMenu(fileName = "NewProducerStructureData", menuName = "WaterCity/Producer Structure Data")]
    public class ProducerStructureData : BuildableStructureData
    {
        public ResourceType OutputType = ResourceType.Water;
    }
}