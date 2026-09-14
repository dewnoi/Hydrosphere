using UnityEngine;

/* namespace is subject to change */
namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "NewStructureData", menuName = "Hydrosphere/Structure Data")]
    public class StructureData : ScriptableObject
    {
        public string StructureName;
        public Vector2Int Size = Vector2Int.one;
        public Sprite Sprite;

        // for structures meant to span a water tile ( WaterGate )
        public bool CanPlaceOnWater = false;
    }
}