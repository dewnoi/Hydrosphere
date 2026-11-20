using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Structures
{
    public abstract class PlayerStructure : Structure
    {
        protected CardinalDirection _facingDirection = CardinalDirection.North;

        public CardinalDirection FacingDirection => _facingDirection;

        public override Vector2Int Size => _data.GetSize(_facingDirection);

        protected override Sprite CurrentSprite => _data.GetSprite(_facingDirection);

        protected override bool FlipX => _data.IsFlipped(_facingDirection);

        // keep rotation data from preview by placementcontroller
        public void SetFacingDirection(CardinalDirection direction)
        {
            _facingDirection = direction;
        }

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