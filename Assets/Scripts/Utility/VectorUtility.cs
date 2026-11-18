using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{ 
    public static class VectorUtility
    {
        public static Vector2Int RemoveZ(Vector3Int pos)
        { 
            return new Vector2Int(pos.x, pos.y);
        }

        public static Vector3Int AddZ(Vector2Int pos, int height)
        {
            return new Vector3Int(pos.x, pos.y, height); 
        }
    }
}