using Hydrosphere.Utility;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Hydrosphere.Rendering
{
    public class WorldTileRenderer : MonoBehaviour
    {
        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private Tilemap _tilemap;

        // TEMP: one-time tool to move water tiles into the terrain Tilemap. Remove after migrating all scenes.
        [ContextMenu("Move Water Tiles Into Terrain Tilemap")]
        private void MoveWaterTilesIntoTerrainTileMap()
        {
            if (_tilemap == null || _tilemap == _waterTilemap)
            {
                Debug.LogError("Assign the terrain Tilemap to _tilemap first.");
                return;
            }

            _waterTilemap.CompressBounds();
            BoundsInt bounds = _waterTilemap.cellBounds;
            
            foreach (Vector3Int position in bounds.allPositionsWithin)
            {
                TileBase tile = _waterTilemap.GetTile(position);

                if (tile == null)
                {
                    continue;
                }

                _tilemap.SetTile(position, tile);
                _waterTilemap.SetTile(position, null);
            }
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        [Header("Tile References")]
        [SerializeField] private List<TileBase> _waterTiles;

        public List<TileBase> WaterTiles => _waterTiles;

        // Returns true if this tile asset is one of the water tiles.
        public bool IsWaterTile(TileBase tile)
        {
            return _waterTiles.Contains(tile);
        }

        public bool IsWaterAt(Vector3Int position)
        {
            TileBase tile = _tilemap.GetTile(position);
            return IsWaterTile(tile);
        }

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
            _tilemap.SetTile(position, waterTile);
        }

        // Sets a water tile directly by amount — edit-mode safe (no coroutine).
        public void SetWaterTileEditModeSafe(Vector3Int position, float waterAmount = 1f)
        {
            UpdateWaterTile(position, waterAmount);
        }

        public void RemoveWaterTile(Vector3Int position)
        {
            if (IsWaterAt(position))
                _tilemap.SetTile(position, null);
        }

        // Removes a water tile directly — edit-mode safe (no coroutine involved).
        public void ClearWaterTileEditModeSafe(Vector3Int position)
        {
            RemoveWaterTile(position);
        }

        public BoundsInt WaterTilemapBounds()
        {
            _tilemap.CompressBounds();
            return _tilemap.cellBounds;
        }

        // TODO: Reads water positions from the Tilemap for now.
        // Switch to WaterManager's data when rendering is reworked.

        public bool HasWaterTile(Vector3Int position)
        {
            return IsWaterAt(position);
        }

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