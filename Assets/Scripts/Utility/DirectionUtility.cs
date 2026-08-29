using System.Collections.Generic;
using UnityEngine;

namespace WaterCity.Utility
{
    public static class DirectionUtility
    {
        public static Vector2Int ToOffset(this CardinalDirection direction)
        {
            switch (direction)
            {
                case CardinalDirection.North:
                    return new Vector2Int(0, 1);
                case CardinalDirection.East:
                    return new Vector2Int(1, 0);
                case CardinalDirection.South:
                    return new Vector2Int(0, -1);
                case CardinalDirection.West:
                    return new Vector2Int(-1, 0);
                default:
                    return Vector2Int.zero;
            }
        }

        public static List<Vector2Int> GetEdgeCells(Vector2Int Size, Vector2Int Origin, CardinalDirection direction)
        {
            /*
                What it do is find a border grid cood (x,y)
            */
            List<Vector2Int> result = new List<Vector2Int>();
            Vector2Int offset = direction.ToOffset();

            if (direction == CardinalDirection.North || direction == CardinalDirection.South)
            {
                int edgeY = direction == CardinalDirection.North
                    ? Origin.y + Size.y - 1 : Origin.y;

                for (int x = 0; x < Size.x; x++)
                {
                    Vector2Int edgeCell = new Vector2Int(Origin.x + x, edgeY);
                    result.Add(edgeCell + offset);
                }
            }
            else
            {
                int edgeX = direction == CardinalDirection.East
                    ? Origin.x + Size.x - 1 : Origin.x;

                for (int y = 0; y < Size.y; y++)
                {
                    Vector2Int edgeCell = new Vector2Int(edgeX, Origin.y + y);
                    result.Add(edgeCell + offset);
                }
            }

            return result;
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