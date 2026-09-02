using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public class WaterGateStructure : PlayerStructure, IProducer, IConsumer, IFlowConnector
    {
        private ProducerConsumerStructureData WaterGateData => (ProducerConsumerStructureData)_data;

        // NOTE : RequiredResource exist in this state for visualizing what we have to do next
        public IReadOnlyList<ResourceAmount> RequiredResource => WaterGateData.RequiredResource;
        public IReadOnlyList<ResourceAmount> Inputs => WaterGateData.Inputs;

        public List<Vector2Int> OutflowCells => DirectionUtility.GetEdgeCells(Size, GridPosition, _facingDirection);
        public List<Vector2Int> InflowCells => DirectionUtility.GetEdgeCells(Size, GridPosition, DirectionUtility.GetOppositeDirection(_facingDirection));
        private float _currentOutputRate = 0f;

        public ResourceType OutputType => WaterGateData.OutputType;
        public float OutputRate => _currentOutputRate;

        // Get water inflow 
        private float CurrentInputRate
        {
            get
            {
                foreach (ResourceAmount input in Inputs)
                {
                    if (input.Type == ResourceType.Water)
                    {
                        return input.Amount;
                    }
                }
                return 0f;
            }
        }

        public void SetOutputRate(float rate)
        {
            _currentOutputRate = Mathf.Clamp(rate, 0f, CurrentInputRate);
        }
    }
}