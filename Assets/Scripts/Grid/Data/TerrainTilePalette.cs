using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hydrosphere.Tilemaps
{
    // Maps each TerrainType to its Surface/Exposed tiles. One shared asset for every scene,
    // so scenes don't each need their own tile references.
    [CreateAssetMenu(fileName = "TerrainTilePalette", menuName = "Hydrosphere/Terrain Tile Palette")]
    public class TerrainTilePalette : ScriptableObject
    {
        // Path under a Resources folder, used when a TileManager has no palette assigned.
        private const string k_DefaultResourcePath = "Tile Sets/TerrainTilePalette";

        // Order matters when two types share a tile: the first entry wins on lookup.
        [SerializeField] private TerrainTiles[] _entries;

        public static TerrainTilePalette LoadDefault() => Resources.Load<TerrainTilePalette>(k_DefaultResourcePath);

        // Returns the tile for a soil type. Falls back to the other variant if one is unassigned.
        public TileBase GetTile(TerrainType terrain, bool useSurface)
        {
            foreach (TerrainTiles entry in _entries)
            {
                if (entry.Type != terrain) continue;
                if (useSurface) return entry.Surface != null ? entry.Surface : entry.Exposed;
                return entry.Exposed != null ? entry.Exposed : entry.Surface;
            }
            return null;
        }

        public TerrainType? GetTerrainType(TileBase tile)
        {
            if (tile == null) return null;

            foreach (TerrainTiles entry in _entries)
                if (tile == entry.Surface || tile == entry.Exposed)
                    return entry.Type;

            return null;
        }

        // True if the tile is a Surface (grass) variant that differs from its Exposed variant.
        public bool IsSurfaceTile(TileBase tile)
        {
            if (tile == null) return false;

            foreach (TerrainTiles entry in _entries)
                if (tile == entry.Surface && entry.Surface != entry.Exposed)
                    return true;

            return false;
        }
    }
}
