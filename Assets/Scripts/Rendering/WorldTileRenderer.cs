using Hydrosphere.Utility;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hydrosphere.Rendering
{
    public class WorldTileRenderer : MonoBehaviour
    {
        [SerializeField] private Tilemap _tilemap;

        [Header("Tile References")]
        [SerializeField] private List<TileBase> _waterTiles;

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