using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Hydrosphere.Utility;

namespace Hydrosphere.Rendering
{
    public class WorldTileRenderer : MonoBehaviour
    {
        [SerializeField] private Tilemap _waterTilemap;

        [Header("Tile References")]
        [SerializeField] private List<TileBase> _waterTiles;

        public List<TileBase> WaterTiles => _waterTiles;
        public void UpdateWaterTile(Vector3Int position, float waterAmount)
        {
            TileBase waterTile;

            // Exceed per block waater
            if (waterAmount > 1) waterTile = _waterTiles[_waterTiles.Count - 1];
            else
            {
                int index = Mathf.FloorToInt(waterAmount * (_waterTiles.Count - 1));
                index = Mathf.Clamp(index, 0, _waterTiles.Count - 2);
                waterTile = _waterTiles[index];
            }

            // get water sprite reference from amount
            _waterTilemap.SetTile(position, waterTile);
        }

        // Sets a water tile directly by amount — edit-mode safe (no coroutine).
        public void SetWaterTileEditModeSafe(Vector3Int position, float waterAmount = 1f)
        {
            UpdateWaterTile(position, waterAmount);
        }

        public void RemoveWaterTile(Vector3Int position)
        {
            _waterTilemap.SetTile(position, null);
        }

        // Removes a water tile directly — edit-mode safe (no coroutine involved).
        public void ClearWaterTileEditModeSafe(Vector3Int position)
        {
            _waterTilemap.SetTile(position, null);
        }

        public BoundsInt WaterTilemapBounds()
        {
            _waterTilemap.CompressBounds();
            return _waterTilemap.cellBounds;
        }

        // TODO: Reads water positions from the Tilemap for now.
        // Switch to WaterManager's data when rendering is reworked.

        public bool HasWaterTile(Vector3Int position)
        {
            return _waterTilemap.HasTile(position);
        }

        public HashSet<Vector3Int> GetWaterBoundCells()
        {
            HashSet<Vector3Int> boundarySets = new HashSet<Vector3Int>();

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                if (!_waterTilemap.HasTile(position))
                    continue;
                // check neighbor if any was empty -> is bound
                foreach (Vector3Int direction in TileDirection.HorizontalDirections)
                {
                    if (!_waterTilemap.HasTile(position + direction))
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

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;

            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                if (_waterTilemap.HasTile(position))
                {
                    cellSets.Add(position);
                }
            }

            return cellSets;
        }
    }
}