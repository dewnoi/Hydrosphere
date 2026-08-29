using UnityEngine;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    public class StoneStructure : WorldStructure, IGatherable
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)data;
        private int gatherAmount;
        private int remainingGathers;

        private void Awake()
        {
            gatherAmount = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
            remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers);

        }

        public ResourceType GatherType => GatherData.GatherType;
        public int GatherAmount => gatherAmount;

        public void OnGathered()
        {
            remainingGathers -= 1;
            if (remainingGathers <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}