using Hydrosphere.Utility;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewProducerConsumerData", menuName = "WaterCity/Producer-Consumer Structure Data")]
    public class ProducerConsumerStructureData : BuildableStructureData
    {
        public ResourceType OutputType;

        public List<ResourceAmount> Inputs;
    }
}