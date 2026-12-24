using System;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;

namespace Hydrosphere.Controller
{
    public enum GridAreaStyle
    {
        TopFace,
        BlockWithLines,
        Block,
        Column
    }

    public class GridAreaOverlay
    {
        private const int k_PixelsPerUnit = 32;
        private const int k_LineWidth = 1;

        private static readonly Vector3 k_SortOffset = SortingLayers.StructureOffset * 0.5f;

        // Shared by every overlay
        public static GridAreaStyle Style { get; set; }

        private readonly GameObject _gameObject;
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private readonly List<int> _drawnHeights = new List<int>();
        private readonly List<Color> _drawnColors = new List<Color>();
        private readonly List<Texture2D> _textures = new List<Texture2D>();

        private IReadOnlyList<Vector3Int> _cells;
        private Func<Vector3Int, Color> _getColor;
        private float _cellScale;
        private GridAreaStyle _drawnStyle;
        private int _usedCount;
        private Sprite _topSprite;
        private Sprite _linedBlockSprite;
        private Sprite _blockSprite;
        private Sprite _sideSprite;

        public GridAreaOverlay(string name, Transform parent = null)
        {
            _gameObject = new GameObject(name);
            if (parent != null) _gameObject.transform.SetParent(parent, false);
            _gameObject.SetActive(false);
        }

        public bool IsVisible => _gameObject.activeSelf;

        public void Show(IReadOnlyList<Vector3Int> cells, Func<Vector3Int, Color> getColor, float cellScale)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null || cells == null)
            {
                Hide();
                return;
            }

            _cells = cells;
            _getColor = getColor;
            _drawnStyle = Style;
            _drawnHeights.Clear();
            _drawnColors.Clear();
            _usedCount = 0;
            if (_topSprite == null) CreateSprites(grid);
            SetCellScale(cellScale);

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int column = new Vector2Int(cells[i].x, cells[i].y);
                int height = grid.GetTopHeight(column);
                var topCell = new Vector3Int(column.x, column.y, height);
                Color color = getColor(topCell);
                _drawnHeights.Add(height);
                _drawnColors.Add(color);
                if (!grid.IsInsideMap(column)) continue;

                Draw(grid, topCell, GetTopSprite(), color);
                if (_drawnStyle != GridAreaStyle.Column) continue;

                for (int z = height - 1; z >= TileManager.Instance.MinElevation; z--)
                    Draw(grid, new Vector3Int(column.x, column.y, z), _sideSprite, color);
            }

            for (int i = _usedCount; i < _renderers.Count; i++)
                _renderers[i].enabled = false;

            _gameObject.SetActive(true);
        }

        public void Refresh()
        {
            if (IsVisible && HasChanged()) Show(_cells, _getColor, _cellScale);
        }

        private void Draw(GridManager grid, Vector3Int cell, Sprite sprite, Color color)
        {
            if (_usedCount == _renderers.Count) _renderers.Add(CreateRenderer());
            SpriteRenderer renderer = _renderers[_usedCount++];
            renderer.enabled = true;
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.transform.position = grid.CellToWorld(cell) + k_SortOffset;
        }

        private Sprite GetTopSprite()
        {
            switch (_drawnStyle)
            {
                case GridAreaStyle.BlockWithLines: return _linedBlockSprite;
                case GridAreaStyle.Block:
                case GridAreaStyle.Column: return _blockSprite;
                default: return _topSprite;
            }
        }

        private bool HasChanged()
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) return false;
            if (Style != _drawnStyle || _cells.Count != _drawnHeights.Count) return true;

            for (int i = 0; i < _cells.Count; i++)
            {
                int height = grid.GetTopHeight(new Vector2Int(_cells[i].x, _cells[i].y));
                if (height != _drawnHeights[i]) return true;
                if (_getColor(new Vector3Int(_cells[i].x, _cells[i].y, height)) != _drawnColors[i]) return true;
            }

            return false;
        }

        public void Hide() => _gameObject.SetActive(false);

        public void Destroy()
        {
            foreach (Sprite sprite in new[] { _topSprite, _linedBlockSprite, _blockSprite, _sideSprite })
                if (sprite != null) UnityEngine.Object.Destroy(sprite);
            foreach (Texture2D texture in _textures)
                UnityEngine.Object.Destroy(texture);
            if (_gameObject != null) UnityEngine.Object.Destroy(_gameObject);
        }

        private SpriteRenderer CreateRenderer()
        {
            var cellObject = new GameObject("Cell");
            cellObject.transform.SetParent(_gameObject.transform, false);

            Vector3 scale = _gameObject.transform.lossyScale;
            cellObject.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            SpriteRenderer renderer = cellObject.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = SortingLayers.GameSpriteLayerId;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            return renderer;
        }

        private void CreateSprites(GridManager grid)
        {
            int width = Mathf.RoundToInt(grid.CellSize.x * k_PixelsPerUnit);
            int faceHeight = Mathf.RoundToInt(grid.CellSize.y * k_PixelsPerUnit);
            float levelHeight = grid.CellToWorld(Vector3Int.forward).y - grid.CellToWorld(Vector3Int.zero).y;
            int sideHeight = Mathf.RoundToInt(levelHeight * k_PixelsPerUnit);

            var facePixels = new Color32[width * faceHeight];
            for (int i = 0; i < facePixels.Length; i++) facePixels[i] = Color.white;
            _topSprite = CreateSprite(grid, facePixels, width, faceHeight, 0);

            _linedBlockSprite = CreateSprite(grid, PaintBlock(width, faceHeight, sideHeight, true, k_LineWidth), width, faceHeight, sideHeight);
            _blockSprite = CreateSprite(grid, PaintBlock(width, faceHeight, sideHeight, true, 0), width, faceHeight, sideHeight);
            _sideSprite = CreateSprite(grid, PaintBlock(width, faceHeight, sideHeight, false, 0), width, faceHeight, sideHeight);
        }

        private static Color32[] PaintBlock(int width, int faceHeight, int sideHeight, bool hasTop, int lineWidth)
        {
            var pixels = new Color32[width * (faceHeight + sideHeight)];
            for (int x = 0; x < width; x++)
            {
                int spread = Mathf.Min(x, width - 1 - x) * faceHeight / width;
                int faceBottom = sideHeight + faceHeight / 2 - 1 - spread;
                int faceTop = sideHeight + faceHeight / 2 + spread;

                for (int y = faceBottom - sideHeight; y < faceBottom; y++)
                    pixels[y * width + x] = Color.white;

                if (!hasTop) continue;
                for (int y = faceBottom + lineWidth; y <= faceTop - lineWidth; y++)
                    pixels[y * width + x] = Color.white;
            }
            return pixels;
        }

        private Sprite CreateSprite(GridManager grid, Color32[] pixels, int width, int faceHeight, int sideHeight)
        {
            int height = faceHeight + sideHeight;
            var texture = new Texture2D(width, height) { filterMode = FilterMode.Point };
            texture.SetPixels32(pixels);
            texture.Apply();
            _textures.Add(texture);

            Vector3 toCenter = grid.CellToWorldAtHeight(Vector2Int.zero, 0) - grid.CellToWorld(Vector3Int.zero);
            var pivot = new Vector2(
                (width * 0.5f - toCenter.x * k_PixelsPerUnit) / width,
                (sideHeight + faceHeight * 0.5f - toCenter.y * k_PixelsPerUnit) / height);
            return Sprite.Create(texture, new Rect(0, 0, width, height), pivot, k_PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private void SetCellScale(float cellScale)
        {
            if (Mathf.Approximately(_cellScale, cellScale)) return;
            _cellScale = cellScale;

            Vector2 center = _topSprite.rect.size * 0.5f;
            Vector2 half = center * cellScale;
            _topSprite.OverrideGeometry(
                new[]
                {
                    center + new Vector2(0f, half.y),
                    center + new Vector2(half.x, 0f),
                    center + new Vector2(0f, -half.y),
                    center + new Vector2(-half.x, 0f)
                },
                new ushort[] { 0, 1, 2, 0, 2, 3 });
        }
    }
}
