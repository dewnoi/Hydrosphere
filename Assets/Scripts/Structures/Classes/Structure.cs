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
        public Vector2Int Size => _data.Size;

        public StructureData Data => _data;

        public virtual void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            _data = structureData;
            GridPosition = gridPosition;

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = _data.Sprite;
                spriteRenderer.sortingLayerID = SortingLayers.GameSpriteLayerId;
                spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot; 

                // Sort by the back edge of the footprint so the full sprite depth is accounted for.
                // int backEdgeY = gridPosition.y + _data.Size.y - 1;
                // spriteRenderer.sortingOrder = 1000 - backEdgeY * 10;
            }

            /*  Structure with 2x2, 3x3 etc grid, its be simplier if we just increase it resolution and use transform
                instead of slicing it and iterate drawing
            */
            transform.localScale = new Vector3(_data.Size.x, _data.Size.y, 1f);
        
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