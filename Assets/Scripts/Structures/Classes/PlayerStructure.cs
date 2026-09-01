using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public abstract class PlayerStructure : Structure
    {
        protected CardinalDirection _facingDirection = CardinalDirection.North;

        public void RotateClockwise()
        {
            switch (_facingDirection)
            {
                case CardinalDirection.North:
                    _facingDirection = CardinalDirection.East;
                    break;
                case CardinalDirection.East:
                    _facingDirection = CardinalDirection.South;
                    break;
                case CardinalDirection.South:
                    _facingDirection = CardinalDirection.West;
                    break;
                case CardinalDirection.West:
                    _facingDirection = CardinalDirection.North;
                    break;
            }
        }
    }
}