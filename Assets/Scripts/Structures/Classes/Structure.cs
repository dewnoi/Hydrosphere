using UnityEngine;
using Hydrosphere.Utility;

/* namespace is subject to change */
namespace Hydrosphere.Structures
{
    // We use abstract since we DO NOT want you to create an Instance from Base Structures
    public abstract class Structure : MonoBehaviour
    {
        // SerializeField allows dev to edit value via inspector
        [SerializeField] protected StructureData _data;

        // public getter/ protected setter
        public Vector2Int GridPosition { get; protected set; }

        // => is somewhat like a @property in python
        public virtual Vector2Int Size => _data.Size;

        protected virtual Sprite CurrentSprite => _data.Sprite;

        protected virtual bool FlipX => false;

        public StructureData Data => _data;
        public StructureType StructureType => _data.StructureType;

        public virtual void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            _data = structureData;
            GridPosition = gridPosition;

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = CurrentSprite;
                spriteRenderer.flipX = FlipX;
                spriteRenderer.sortingLayerID = SortingLayers.StructureLayerId;
                // Sort by the back edge of the footprint so the full sprite depth is accounted for.
                int backEdgeY = gridPosition.y + Size.y - 1;
                spriteRenderer.sortingOrder = SortingOrders.FromCellY(backEdgeY);
            }

            /*  Structure with 2x2, 3x3 etc grid, its be simplier if we just increase it resolution and use transform
                instead of slicing it and iterate drawing
            */
            transform.localScale = new Vector3(Size.x, Size.y, 1f);
        }

        protected void FitCollider()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            if (sr != null && sr.sprite != null)
            {
                col.size = sr.sprite.bounds.size;
                col.offset = sr.sprite.bounds.center;
            }
        }
    }
}