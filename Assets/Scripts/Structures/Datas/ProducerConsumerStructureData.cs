using UnityEngine;
using System.Collections.Generic;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    [CreateAssetMenu(fileName = "NewProducerConsumerData", menuName = "WaterCity/Producer-Consumer Structure Data")]
    public class ProducerConsumerStructureData : BuildableStructureData
    {
        public ResourceType OutputType;

        public List<ResourceAmount> Inputs;
    }
}