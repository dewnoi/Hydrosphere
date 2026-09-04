using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class StorageStructure : PlayerStructure
    {
        private StorageStructureData StorageData => (StorageStructureData)_data;

        private readonly Dictionary<ResourceType, float> _stored = new Dictionary<ResourceType, float>();

        public IReadOnlyList<ResourceAmount> RequiredResource => StorageData.RequiredResource;
        public float CapacityPerSlot => StorageData.CapacityPerSlot;

        // --- Query ---

        public float GetAmount(ResourceType type)
        {
            _stored.TryGetValue(type, out float amount);
            return amount;
        }

        public float GetAvailableSpace(ResourceType type)
            => CapacityPerSlot - GetAmount(type);


        // Adds as much as fits. Returns the overflow that couldn't be stored.
        public float AddResource(ResourceType type, float amount)
        {
            float space = GetAvailableSpace(type);
            float toStore = Mathf.Min(amount, space);
            _stored[type] = GetAmount(type) + toStore;
            return amount - toStore;
        }

        // Removes up to the requested amount. Returns how much was actually taken.
        public float RemoveResource(ResourceType type, float amount)
        {
            float available = GetAmount(type);
            float toRemove = Mathf.Min(amount, available);
            _stored[type] = available - toRemove;
            return toRemove;
        }

        public IReadOnlyDictionary<ResourceType, float> Stored => _stored;
    }
}
