using UnityEngine;

namespace Hydrosphere.Utility
{
    public enum TerrainType
    {
        Clay,
        Loam,
        Sandy,
        Water,
        Concrete,
        Bedrock     // Unremovable base layer under the map (z = -1)
    }
}
