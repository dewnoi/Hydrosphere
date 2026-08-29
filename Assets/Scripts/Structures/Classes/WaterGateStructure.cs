using System.Collections.Generic;
using UnityEngine;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    public class WaterGateStructure : PlayerStructure, IProducer, IConsumer, IFlowConnector
    {
        private ProducerConsumerStructureData WaterGateData => (ProducerConsumerStructureData)data;

        // NOTE : RequiredResource exist in this state for visualizing what we have to do next
        public IReadOnlyList<ResourceAmount> RequiredResource => WaterGateData.RequiredResource;
        public IReadOnlyList<ResourceAmount> Inputs => WaterGateData.Inputs;

        public List<Vector2Int> OutflowCells => DirectionUtility.GetEdgeCells(Size, GridPosition, FacingDirection);
        public List<Vector2Int> InflowCells => DirectionUtility.GetEdgeCells(Size, GridPosition, DirectionUtility.GetOppositeDirection(FacingDirection));
        private float CurrentOutputRate = 0f;

        public ResourceType OutputType => WaterGateData.OutputType;
        public float OutputRate => CurrentInputRate;

        // Get water inflow 
        private float CurrentInputRate
        {
            get
            {
                foreach (ResourceAmount input in Inputs)
                {
                    if (input.type == ResourceType.Water)
                    {
                        return input.amount;
                    }
                }
                return 0f;
            }
        }

        public void SetOutputRate(float rate)
        {
            CurrentOutputRate = Mathf.Clamp(rate, 0f, CurrentInputRate);
        }
    }
}