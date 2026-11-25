using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hydrosphere.Labor
{
    // Root sorts as one item from its position (front corner of a cell, set by LaborMovement).
    // The sprite and collider sit on a child: feet on the top-face center, plus the walk offset from LaborMovement
    [RequireComponent(typeof(SortingGroup))]
    public class LaborView : MonoBehaviour
    {
        private const string k_SpriteObjectName = "Sprite";

        // For debug
        private const int k_SquareTextureSize = 32;
        private const float k_HoverBrightness = 1.35f;
        private static Sprite _sharedSquareSprite;
        [SerializeField] private Color _bodyColor = Color.white;

        private LaborUnit _unit;
        private SpriteRenderer _spriteRenderer;
        private BoxCollider2D _collider;
        private Transform _spriteTransform;

        // Visual offset used while walking to other cells
        private Vector2 _visualOffset;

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

        // Hover bar, called by LaborSpriteMouse on the child
        // LaborMovement keeps the root on the sort cell and moves the drawing with this
        public void SetVisualOffset(Vector2 offset)
        {
            _visualOffset = offset;
            UpdateSpriteOffset();
        }

        public void HandleMouseEnter()
        {
            LaborSelection.SetHovered(Unit);
            ApplyBodyColor();
        }

        public void HandleMouseExit()
        {
            LaborSelection.ClearHovered(Unit);
            ApplyBodyColor();
        }

        // Click to select labor
        public void HandleMouseDown()
        {
            if (GameInput.IsBlocked) return;

            LaborSelection.ToggleSelected(Unit);
        }

        private void SetUpSpriteObject()
        {
            if (_spriteTransform != null) return;

            var spriteObject = new GameObject(k_SpriteObjectName);
            _spriteTransform = spriteObject.transform;
            _spriteTransform.SetParent(transform, false);

            _spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            _collider = spriteObject.AddComponent<BoxCollider2D>();
            spriteObject.AddComponent<LaborSpriteMouse>().Bind(this);

            SortingGroup group = GetComponent<SortingGroup>();
            group.sortingLayerID = SortingLayers.GameSpriteLayerId;
        }

        // Update visual offset
        private void UpdateSpriteOffset()
        {
            if (_spriteTransform == null) return;

            LaborManager manager = LaborManager.Instance;
            Vector2 toCenter = manager.Navigation.SpriteOffset;
            float feetLift = _spriteRenderer.sprite != null ? -_spriteRenderer.sprite.bounds.min.y : 0f;

            _spriteTransform.localPosition = toCenter + new Vector2(0f, feetLift) + _visualOffset;
        }

        // Check visual
        private void EnsureVisualsReady(LaborDefinition definition)
        {
            SetUpSpriteObject();

            if (definition != null && definition.Sprite != null)
            {
                _spriteRenderer.sprite = definition.Sprite;
            }
            else if (_spriteRenderer.sprite == null)
            {
                _spriteRenderer.sprite = GetSharedSquareSprite();
            }

            _spriteRenderer.sortingLayerID = SortingLayers.GameSpriteLayerId;

            UpdateSpriteOffset();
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

            _collider.size = _spriteRenderer.sprite.bounds.size;
            _collider.offset = _spriteRenderer.sprite.bounds.center;
        }
    }
}
