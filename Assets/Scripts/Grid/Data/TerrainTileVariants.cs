using UnityEngine.Tilemaps;
using Hydrosphere.Utility;

namespace Hydrosphere.Rendering
{
    // Both tile variants of one soil type. Grass is a surface cover, not a soil type:
    // Surface = original generated ground (grass), Exposed = bare soil (dug, filled, or buried).
    [System.Serializable]
    public struct TerrainTileVariants
    {
        public TerrainType Type;
        public TileBase Surface;
        public TileBase Exposed;
    }
}
