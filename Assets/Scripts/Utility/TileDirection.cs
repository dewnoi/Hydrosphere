using UnityEngine;

namespace Hydrosphere.Utility{ 
    public static class TileDirection{ 
        public static Vector3Int north = Vector3Int.up; 
        public static Vector3Int south = Vector3Int.down; 
        public static Vector3Int west = Vector3Int.left; 
        public static Vector3Int east = Vector3Int.right; 

        public static readonly Vector3Int[] HorizontalDirections = new Vector3Int[] {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
        };

        public static readonly Vector3Int DownDirection = new Vector3Int(0, 0, -1);
        public static readonly Vector3Int UpDirection = new Vector3Int(0, 0, 1);

    }
}