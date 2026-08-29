using System.Collections.Generic;
using UnityEngine;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    public class HouseStructure : PlayerStructure, IProducer
    {
        private BuildableStructureData BuildData => (BuildableStructureData)data;
        private ProducerStructureData ProducerData => (ProducerStructureData)data;

        // Allow to Count, access index but not Add or Remove
        public IReadOnlyList<ResourceAmount> RequiredResource => BuildData.RequiredResource;

        public ResourceType OutputType => ProducerData.OutputType;

    }
}