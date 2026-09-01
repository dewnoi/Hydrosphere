using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public class HouseStructure : PlayerStructure, IProducer
    {
        private BuildableStructureData BuildData => (BuildableStructureData)_data;
        private ProducerStructureData ProducerData => (ProducerStructureData)_data;

        // Allow to Count, access index but not Add or Remove
        public IReadOnlyList<ResourceAmount> RequiredResource => BuildData.RequiredResource;

        public ResourceType OutputType => ProducerData.OutputType;

    }
}