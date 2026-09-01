using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    // Interface for Structure that has inflow and outflow. (Pond, Dam, WaterGate etc.)
    public interface IFlowConnector
    {
        List<Vector2Int> OutflowCells { get; }
        List<Vector2Int> InflowCells { get; }
    }
}