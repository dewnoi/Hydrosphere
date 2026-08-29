using UnityEngine;
using WaterCity.Utility;

namespace WaterCity.Structures
{
    public abstract class PlayerStructure : Structure
    {
        protected CardinalDirection FacingDirection = CardinalDirection.North;

        public void RotateClockwise()
        {
            switch (FacingDirection)
            {
                case CardinalDirection.North:
                    FacingDirection = CardinalDirection.East;
                    break;
                case CardinalDirection.East:
                    FacingDirection = CardinalDirection.South;
                    break;
                case CardinalDirection.South:
                    FacingDirection = CardinalDirection.West;
                    break;
                case CardinalDirection.West:
                    FacingDirection = CardinalDirection.North;
                    break;
            }
        }
    }
}