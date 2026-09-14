using UnityEngine;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewStorageStructureData", menuName = "Hydrosphere/Storage Structure Data")]
    public class StorageStructureData : BuildableStructureData
    {
        // Maximum amount of each resource type this storage can hold
        public int CapacityPerSlot = 100;
    }
}
