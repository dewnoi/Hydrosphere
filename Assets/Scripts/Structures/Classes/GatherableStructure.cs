using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public class GatherableStructure : WorldStructure, IGatherable
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)_data;
        private int _gatherAmount = 0;
        private int _remainingGathers;

        private void Awake()
        {
            _remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers);
            _gatherAmount = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
        }

        public ResourceType GatherType => GatherData.GatherType;
        public int GatherAmount => _gatherAmount;

        // NOTE : My plan is wait for Labor and Resource system to be stable to implement it further, the only reason I halfly implement is due to Interface.
        public void OnGathered()
        {
            _remainingGathers -= 1;
            if (_remainingGathers <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}