using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using Hydrosphere.Flood;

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

        private bool _checksFlood;

        public float FloodFraction { get; private set; }
        public FloodLevel CurrentFloodLevel { get; private set; }
        public bool IsFlooded => CurrentFloodLevel != FloodLevel.None;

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

            // Previews and structures meant to stand in water never flood.
            _checksFlood = !_data.CanPlaceOnWater && GetComponent<PlacementPreview>() == null;
        }

        // Update for every structure to check if flooded?
        protected virtual void Update()
        {
            if (!_checksFlood) return;

            FloodFraction = MeasureFlood();
            FloodLevel level = FloodThresholds.GetLevel(FloodFraction);

            if (level != CurrentFloodLevel)
                Debug.Log($"[Flood] {name}: {CurrentFloodLevel} = {level} ({FloodFraction:P0})");

            CurrentFloodLevel = level;
            if (IsFlooded)
            {
                ApplyFloodEffect();
            }
            
        }

        // Check flood for structure
        private float MeasureFlood()
        {
            if (GridManager.Instance == null) return 0f;

            Vector2Int size = Size;
            int height = Mathf.Max(1, _data.Height);

            float water = 0f;
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                {
                    var column = new Vector2Int(GridPosition.x + x, GridPosition.y + y);
                    int ground = GridManager.Instance.GetGroundHeight(column);

                    for (int h = 1; h <= height; h++)
                    {
                        if (GridManager.Instance.TryGetCell(new Vector3Int(column.x, column.y, ground + h), out GridCell cell) && cell.HasWater)
                            water += Mathf.Clamp01(cell.WaterAmount);
                    }
                }

            return water / (size.x * size.y * height);
        }

        // Called every frame while flood
        protected virtual void ApplyFloodEffect() { }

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