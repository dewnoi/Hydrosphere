using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class LaborView : MonoBehaviour
    {
        // For debug
        private const int k_SquareTextureSize = 32;
        private const float k_HoverBrightness = 1.35f;
        private static Sprite _sharedSquareSprite;
        [SerializeField] private Color _bodyColor = Color.white;

        private LaborUnit _unit;
        private SpriteRenderer _spriteRenderer;
        private int _lastCellY = int.MinValue;

        private LaborUnit Unit
        {
            get
            {
                if (_unit == null) _unit = GetComponent<LaborUnit>();
                return _unit;
            }
        }

        private void Awake()
        {
            EnsureVisualsReady(null);
        }

        // Take sprite and color from the species
        public void Apply(LaborDefinition definition)
        {
            if (definition != null)
            {
                _bodyColor = definition.BodyColor;
            }

            EnsureVisualsReady(definition);
        }

        // Lower row draws in front
        public void SetRow(int cellY)
        {
            if (cellY == _lastCellY || _spriteRenderer == null)
            {
                return;
            }

            _lastCellY = cellY;
            _spriteRenderer.sortingOrder = SortingOrders.FromCellY(cellY);
        }

        // Hover bar
        private void OnMouseEnter()
        {
            LaborSelection.SetHovered(Unit);
            ApplyBodyColor();
        }

        private void OnMouseExit()
        {
            LaborSelection.ClearHovered(Unit);
            ApplyBodyColor();
        }

        // Click to select labor
        private void OnMouseDown()
        {
            if (GameInput.IsBlocked) return;

            LaborSelection.ToggleSelected(Unit);
        }

        // Check visual
        private void EnsureVisualsReady(LaborDefinition definition)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_spriteRenderer == null)
            {
                return;
            }

            if (definition != null && definition.Sprite != null)
            {
                _spriteRenderer.sprite = definition.Sprite;
                _spriteRenderer.sortingLayerName = definition.SortingLayer;
            }
            else
            {
                if (_spriteRenderer.sprite == null)
                {
                    _spriteRenderer.sprite = GetSharedSquareSprite();
                }

                // For Debug
                _spriteRenderer.sortingLayerName = SortingLayers.LaborLayer;
            }

            ApplyBodyColor();
            FitColliderToSprite();
        }

        // Brighter when mouse point
        // Real sprite keep its own color, only the placeholder square is tinted
        private void ApplyBodyColor()
        {
            if (_spriteRenderer == null || _spriteRenderer.sprite != _sharedSquareSprite)
            {
                return;
            }

            _spriteRenderer.color = LaborSelection.IsHovered(Unit) ? _bodyColor * k_HoverBrightness : _bodyColor;
        }

        // Make white square, remove when have sprite
        private static Sprite GetSharedSquareSprite()
        {
            if (_sharedSquareSprite != null)
            {
                return _sharedSquareSprite;
            }

            Texture2D texture = new Texture2D(k_SquareTextureSize, k_SquareTextureSize);
            texture.filterMode = FilterMode.Point;
            texture.hideFlags = HideFlags.HideAndDontSave;

            Color[] pixels = new Color[k_SquareTextureSize * k_SquareTextureSize];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();

            Rect fullRect = new Rect(0f, 0f, k_SquareTextureSize, k_SquareTextureSize);
            Vector2 center = new Vector2(0.5f, 0.5f);

            _sharedSquareSprite = Sprite.Create(texture, fullRect, center, k_SquareTextureSize);
            _sharedSquareSprite.hideFlags = HideFlags.HideAndDontSave;

            return _sharedSquareSprite;
        }

        // Auto added collider
        private void FitColliderToSprite()
        {
            if (_spriteRenderer.sprite == null)
            {
                return;
            }

            BoxCollider2D boxCollider = GetComponent<BoxCollider2D>();

            if (boxCollider != null)
            {
                boxCollider.size = _spriteRenderer.sprite.bounds.size;
                boxCollider.offset = _spriteRenderer.sprite.bounds.center;
            }
        }
    }
}
