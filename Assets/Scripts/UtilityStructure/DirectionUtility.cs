using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    public static class DirectionUtility
    {
        /* rotated 90 deg from plain grid-axis directions.
          eg placed at (6,5), North (7,5), South (5,5), West (6,6), East (6,4).
        */
        public static Vector2Int ToOffset(this CardinalDirection direction)
        {
            switch (direction)
            {
                case CardinalDirection.North:
                    return new Vector2Int(1, 0);
                case CardinalDirection.East:
                    return new Vector2Int(0, -1);
                case CardinalDirection.South:
                    return new Vector2Int(-1, 0);
                case CardinalDirection.West:
                    return new Vector2Int(0, 1);
                default:
                    return Vector2Int.zero;
            }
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

        /* "North" here is NOT the same "North" as ToOffset() above.
           ToOffset().North        = (1, 0)
           ToTileDirection().North = (0, 1, 0)
        */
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
                default:
                    return CardinalDirection.East;
            }
        }

    }
}