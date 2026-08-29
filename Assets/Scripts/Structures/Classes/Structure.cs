using UnityEngine;

/* namespace is subject to change */
namespace WaterCity.Structures
{
    // We use abstract since we DO NOT want you to create an Instance from Base Structures
    public abstract class Structure : MonoBehaviour
    {
        // SerializeField allows dev to edit value via inspector
        [SerializeField] protected StructureData data;

        // public getter/ protected setter 
        public Vector2Int GridPosition { get; protected set; }

        // => is somewhat like a @property in python
        public Vector2Int Size => data.Size;

        public virtual void Initialize( StructureData structureData, Vector2Int gridPosition )
        {
            data = structureData;
            GridPosition = gridPosition;

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) {
                spriteRenderer.sprite = data.Sprite;
            }

            /*  Structure with 2x2, 3x3 etc grid, its be simplier if we just increase it resolution and use transform
                instead of slicing it and iterate drawing
            */
            transform.localScale = new Vector3(data.Size.x, data.Size.y, 1f);
        }
    }
}
