using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewProducerStructureData", menuName = "Hydrosphere/Producer Structure Data")]
    public class ProducerStructureData : BuildableStructureData
    {
        public ResourceType OutputType = ResourceType.Water;
    }
}