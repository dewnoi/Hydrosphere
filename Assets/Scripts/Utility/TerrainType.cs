using UnityEngine;

namespace Hydrosphere.Utility
{
    // The numbers are saved in assets (TerrainTilePalette, Inspector fields), so never reorder or renumber them.
    public enum TerrainType
    {
        Clay = 0,
        Loam = 1,
        Sandy = 2,
        Empty = 3,      // No ground: air, or surface water when the cell has water. Took the old unused Water slot
        Concrete = 4,
        Bedrock = 5     // Unremovable base layer under the map (z = -1)
    }
}
