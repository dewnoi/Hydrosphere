using UnityEngine;
using Hydrosphere.Utility;

/* namespace is subject to change */
namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewStructureData", menuName = "Hydrosphere/Structure Data")]
    public class StructureData : ScriptableObject
    {
        public string StructureName;
        [TextArea(1, 3)] public string Description;
        public Vector2Int Size = Vector2Int.one;
        [Min(1)] public int Height = 1;
        public Sprite Sprite;
        public Sprite BackSprite;
        public StructureType StructureType = StructureType.Special;

        // for structures meant to span a water tile ( WaterGate )
        public bool CanPlaceOnWater = false;

        public Sprite GetSprite(CardinalDirection facing)
        {
            bool back = facing == CardinalDirection.South || facing == CardinalDirection.West;
            return back && BackSprite != null ? BackSprite : Sprite;
        }

        public bool IsFlipped(CardinalDirection facing)
        {
            return facing == CardinalDirection.East || facing == CardinalDirection.West;
        }

        // Swap axes
        public Vector2Int GetSize(CardinalDirection facing)
        {
            bool sideways = facing == CardinalDirection.East || facing == CardinalDirection.West;
            return sideways ? new Vector2Int(Size.y, Size.x) : Size;
        }
    }
}