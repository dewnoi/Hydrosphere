using Hydrosphere.Utility;
using Hydrosphere.Tilemaps;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hydrosphere.Rendering
{
    // The only class that reads or writes the world Tilemap. Ground and water share it.
    public class WorldTileRenderer : MonoBehaviour
    {
        [SerializeField] private Tilemap _tilemap;

        [Header("Tile References")]
        [SerializeField] private TerrainTilePalette _terrainPalette; // Leave empty to use the shared default from Resources
        [SerializeField] private List<TileBase> _waterTiles;

        // Kept apart from _terrainPalette so the default never gets saved into the scene.
        private TerrainTilePalette _resolvedTerrainPalette;

        // Resolved lazily so edit-mode tools (no Awake) also get the default palette.
        private TerrainTilePalette TerrainPalette
        {
            get
            {
                if (_resolvedTerrainPalette == null)
                    _resolvedTerrainPalette = _terrainPalette != null ? _terrainPalette : TerrainTilePalette.LoadDefault();
                return _resolvedTerrainPalette;
            }
        }

        // Terrain

        // Terrain type of the tile at this cell, or null if it's empty or not a ground tile (e.g. water).
        public TerrainType? GetTerrainAt(Vector3Int position)
        {
            TileBase tile = _tilemap.GetTile(position);
            return tile != null ? TerrainPalette.GetTerrainType(tile) : null;
        }

        public bool HasTerrainAt(Vector3Int position) => GetTerrainAt(position).HasValue;

        // useSurface picks the grass top (Surface) or the bare soil (Exposed) tile. Safe to call in edit mode.
        public void SetTerrainTile(Vector3Int position, TerrainType terrain, bool useSurface)
        {
            _tilemap.SetTile(position, TerrainPalette.GetTile(terrain, useSurface));
        }

        // Only removes ground tiles, never water. Safe to call in edit mode.
        public void RemoveTerrainTile(Vector3Int position)
        {
            if (HasTerrainAt(position))
                _tilemap.SetTile(position, null);
        }

        // Swaps a ground tile between its Surface and Exposed tile, keeping the terrain type.
        public void SetTerrainVariant(Vector3Int position, bool useSurface)
        {
            TerrainType? terrain = GetTerrainAt(position);
            if (terrain.HasValue)
                SetTerrainTile(position, terrain.Value, useSurface);
        }

        // Water

        public List<TileBase> WaterTiles => _waterTiles;

        // Returns true if this tile asset is one of the water tiles.
        private bool IsWaterTile(TileBase tile)
        {
            return _waterTiles.Contains(tile);
        }

        public bool IsWaterAt(Vector3Int position)
        {
            TileBase tile = _tilemap.GetTile(position);
            return IsWaterTile(tile);
        }

        // Picks the water tile for the amount and draws it. Safe to call in edit mode.
        public void UpdateWaterTile(Vector3Int position, float waterAmount)
        {
            TileBase waterTile;

            // More than one block of water
            if (waterAmount > 1) waterTile = _waterTiles[_waterTiles.Count - 1];
            else
            {
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 2);
                waterTile = _waterTiles[index];
            }

            // get water sprite reference from amount
            _tilemap.SetTile(position, waterTile);
        }

        // Only removes water tiles, never ground. Safe to call in edit mode.
        public void RemoveWaterTile(Vector3Int position)
        {
            if (IsWaterAt(position))
                _tilemap.SetTile(position, null);
        }

        public BoundsInt TilemapBounds()
        {
            _tilemap.CompressBounds();
            return _tilemap.cellBounds;
        }

        // TODO: These are water system queries, not rendering. They read water positions from the Tilemap for now.
        // Move them to the water side once water data no longer lives in the Tilemap (RefactorTileRendering).

        public HashSet<Vector3Int> GetWaterBoundCells()
        {
            HashSet<Vector3Int> boundarySets = new HashSet<Vector3Int>();

            _tilemap.CompressBounds();
            BoundsInt bounds = _tilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                if (!IsWaterAt(position))
                    continue;
                // A water cell is on the boundary if any horizontal neighbor is not water
                foreach (Vector3Int direction in TileDirection.HorizontalDirections)
                {
                    if (!IsWaterAt(position + direction))
                    {
                        boundarySets.Add(position);
                        break;
                    }
                }
            }

            return boundarySets;
        }

        public HashSet<Vector3Int> GetAllWaterCells()
        {
            HashSet<Vector3Int> cellSets = new HashSet<Vector3Int>();

            _tilemap.CompressBounds();
            BoundsInt bounds = _tilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                if (IsWaterAt(position))
                {
                    cellSets.Add(position);
                }
            }

            return cellSets;
        }
    }
}