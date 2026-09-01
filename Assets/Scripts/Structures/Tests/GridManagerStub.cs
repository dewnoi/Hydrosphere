//This is also stub to show how my code should work. WILL NOT BE FURTHUR USE
//Keep in mind this is only 2D grid, havent implement Height and Depth yet, the z-axis stated in this repo is for sole purpose of camera.

using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class GridManagerStub : MonoBehaviour
    {
        [SerializeField] private int _gridWidth = 21;
        [SerializeField] private int _gridHeight = 10;

        [SerializeField] private float _cellSize = 1f;

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return new Vector3(cell.x * _cellSize, cell.y * _cellSize, 0f);
        }

        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            int x = Mathf.FloorToInt(worldPosition.x / _cellSize);
            int y = Mathf.FloorToInt(worldPosition.y / _cellSize);
            return new Vector2Int(x, y);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.gray;

            for (int x = 0; x <= _gridWidth; x++)
            {
                Vector3 start = new Vector3(x * _cellSize, 0f, 0f);
                Vector3 end = new Vector3(x * _cellSize, _gridHeight * _cellSize, 0f);
                Gizmos.DrawLine(start, end);
            }

            for (int y = 0; y <= _gridHeight; y++)
            {
                Vector3 start = new Vector3(0f, y * _cellSize, 0f);
                Vector3 end = new Vector3(_gridWidth * _cellSize, y * _cellSize, 0f);
                Gizmos.DrawLine(start, end);
            }
        }

        // Using Hashset is generally faster.
        private readonly HashSet<Vector2Int> _occupiedCells = new HashSet<Vector2Int>();

        // Check whether the grid cood is outbound or occupied
        public bool CanPlace(Vector2Int origin, Vector2Int size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    Vector2Int cell = origin + new Vector2Int(x, y);

                    if (!IsInBounds(cell))
                    {
                        return false;
                    }

                    if (_occupiedCells.Contains(cell))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public void Place(Vector2Int origin, Vector2Int size)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    _occupiedCells.Add(origin + new Vector2Int(x, y));
                }
            }
        }

        public Vector3 CellToWorldCenter(Vector2Int cell, Vector2Int size)
        {
            return CellToWorld(cell) + new Vector3(size.x * _cellSize * 0.5f, size.y * _cellSize * 0.5f, 0f);
        }

        private bool IsInBounds(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < _gridWidth && cell.y >= 0 && cell.y < _gridHeight;
        }
    }
}