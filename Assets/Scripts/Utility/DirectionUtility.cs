using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    public static class DirectionUtility
    {
        /* get tile direction from TileDorection instead (One source of truth)
         * NOTE : Might reduce to one file that do all Direction stuff
        */
        public static Vector2Int ToOffset(this CardinalDirection direction)
        {
            Vector3Int dir = direction.ToTileDirection();
            return new Vector2Int(dir.x, dir.y);
        }

        public static List<Vector2Int> GetEdgeCells(Vector2Int size, Vector2Int origin, CardinalDirection direction)
        {
            /*
                What it do is find a border grid cood (x,y)
            */
            List<Vector2Int> result = new List<Vector2Int>();
            Vector2Int offset = direction.ToOffset();

            if (direction == CardinalDirection.North || direction == CardinalDirection.South)
            {
                int edgeX = direction == CardinalDirection.North
                    ? origin.x + size.x - 1 : origin.x;

                for (int y = 0; y < size.y; y++)
                {
                    Vector2Int edgeCell = new Vector2Int(edgeX, origin.y + y);
                    result.Add(edgeCell + offset);
                }
            }
            else
            {
                int edgeY = direction == CardinalDirection.West
                    ? origin.y + size.y - 1 : origin.y;

                for (int x = 0; x < size.x; x++)
                {
                    Vector2Int edgeCell = new Vector2Int(origin.x + x, edgeY);
                    result.Add(edgeCell + offset);
                }
            }

            return result;
        }

        // get area by size origin and margin
        public static List<Vector2Int> GetAreaCells(Vector2Int size, Vector2Int origin, int margin)
        {
            List<Vector2Int> result = new List<Vector2Int>();

            for (int x = -margin; x < size.x + margin; x++)
            {
                for (int y = -margin; y < size.y + margin; y++)
                {
                    result.Add(new Vector2Int(origin.x + x, origin.y + y));
                }
            }

            return result;
        }

        public static Vector3Int ToTileDirection(this CardinalDirection direction)
        {
            switch (direction)
            {
                case CardinalDirection.North:
                    return TileDirection.north;
                case CardinalDirection.East:
                    return TileDirection.east;
                case CardinalDirection.South:
                    return TileDirection.south;
                case CardinalDirection.West:
                    return TileDirection.west;
                default:
                    return TileDirection.north;
            }
        }

        public static CardinalDirection GetOppositeDirection(CardinalDirection direction)
        {
            // What it does is only flip direction value
            switch (direction)
            {
                case CardinalDirection.North:
                    return CardinalDirection.South;
                case CardinalDirection.East:
                    return CardinalDirection.West;
                case CardinalDirection.South:
                    return CardinalDirection.North;
                case CardinalDirection.West:
                    return CardinalDirection.East;
                default:
                    return CardinalDirection.East;
            }
        }

    }
}