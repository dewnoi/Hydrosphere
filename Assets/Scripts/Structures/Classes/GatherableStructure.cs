using UnityEngine;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    public class GatherableStructure : WorldStructure, IGatherable
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)data;
        private int gatherAmount = 0;
        private int remainingGathers;

        private void Awake()
        {
            remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers);
            gatherAmount = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
        }

        public ResourceType GatherType => GatherData.GatherType;
        public int GatherAmount => gatherAmount;

        // NOTE : My plan is wait for Labor and Resource system to be stable to implement it further, the only reason I halfly implement is due to Interface.
        public void OnGathered()
        {
            remainingGathers -= 1;
            if (remainingGathers <= 0 )
            {
                Destroy(gameObject);
            }
        }
    }
}