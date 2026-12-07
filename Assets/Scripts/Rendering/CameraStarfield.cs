using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Rendering
{
    // This is for temporary use. To visualize what I mean by space full of star. Might be replaced by real assets or real Rendering afterward.

    [RequireComponent(typeof(Camera))]
    public class CameraStarfield : MonoBehaviour
    {
        [System.Serializable]
        private class Layer
        {
            [Range(0f, 1f)] public float Parallax = 0.1f; // 0 = fixed to the screen, 1 = moves with the world
            [Range(0f, 0.05f)] public float Density = 0.004f; // Chance per pixel of the tile to be a star
            [Range(0f, 1f)] public float Brightness = 0.6f;
        }

        private const int k_TileSize = 256; // Star pattern size in star pixels, repeated across the screen
        private const int k_BaseSortingOrder = -10000; // Below every world sprite and tilemap

        [SerializeField] private Color _spaceColor = Color.black;
        [SerializeField, Min(1)] private int _starPixelSize = 2; // Screen pixels per star pixel
        [SerializeField] private int _seed = 676767;

        [SerializeField] private Layer[] _layers =
        {
            new Layer { Parallax = 0.05f, Density = 0.006f, Brightness = 0.45f },
            new Layer { Parallax = 0.15f, Density = 0.002f, Brightness = 0.85f },
        };

        [Header("Twinkle")]
        [SerializeField, Min(0)] private int _twinkleCount = 30;
        [SerializeField, Min(1)] private int _minTwinkleSeconds = 1;
        [SerializeField, Min(1)] private int _maxTwinkleSeconds = 3;

        private Camera _camera;
        private Vector3 _lastCameraPosition;

        private readonly List<SpriteRenderer> _layerRenderers = new List<SpriteRenderer>();
        private readonly List<Vector2> _layerOffsets = new List<Vector2>();
        private Vector2 _layerTiles; // Last tile count, so the tiled size is only set when it changes

        private readonly List<Twinkle> _twinkles = new List<Twinkle>();
        private Sprite _twinkleSprite;

        private class Twinkle
        {
            public SpriteRenderer Renderer;
            public Vector2 ScreenPoint;
            public float Duration;
            public float Time;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = _spaceColor;

            Random.State previous = Random.state;
            Random.InitState(_seed);

            for (int i = 0; i < _layers.Length; i++)
                CreateLayer(_layers[i], i);

            _twinkleSprite = CreateTwinkleSprite();
            for (int i = 0; i < _twinkleCount; i++)
                _twinkles.Add(CreateTwinkle(i));

            Random.state = previous;
            _lastCameraPosition = transform.position;
        }

        private void OnDestroy()
        {
            foreach (SpriteRenderer renderer in _layerRenderers)
                DestroySprite(renderer != null ? renderer.sprite : null);

            DestroySprite(_twinkleSprite);
        }

        private static void DestroySprite(Sprite sprite)
        {
            if (sprite == null) return;

            Destroy(sprite.texture);
            Destroy(sprite);
        }

        private void CreateLayer(Layer layer, int index)
        {
            var texture = new Texture2D(k_TileSize, k_TileSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };

            var clear = new Color(1f, 1f, 1f, 0f);
            var star = new Color(1f, 1f, 1f, layer.Brightness);
            var pixels = new Color[k_TileSize * k_TileSize];
            for (int p = 0; p < pixels.Length; p++)
                pixels[p] = Random.value < layer.Density ? star : clear;
            texture.SetPixels(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, k_TileSize, k_TileSize),
                new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);

            SpriteRenderer renderer = CreateChildRenderer($"StarLayer{index}", sprite, k_BaseSortingOrder + 1 + index);
            renderer.drawMode = SpriteDrawMode.Tiled;

            _layerRenderers.Add(renderer);
            _layerOffsets.Add(Vector2.zero);
        }

        private static Sprite CreateTwinkleSprite()
        {
            var texture = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color(1f, 1f, 1f, 0f);
            texture.SetPixels(new[]
            {
                clear, Color.white, clear,
                Color.white, Color.white, Color.white,
                clear, Color.white, clear,
            });
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), 1f);
        }

        private Twinkle CreateTwinkle(int index)
        {
            var twinkle = new Twinkle
            {
                Renderer = CreateChildRenderer($"Twinkle{index}", _twinkleSprite, k_BaseSortingOrder + 1 + _layers.Length),
            };
            Respawn(twinkle);
            twinkle.Time = Random.value * twinkle.Duration; // Start at different points so they don't pulse together
            return twinkle;
        }

        private void Respawn(Twinkle twinkle)
        {
            twinkle.ScreenPoint = new Vector2(Random.value, Random.value);
            twinkle.Duration = Random.Range(_minTwinkleSeconds, Mathf.Max(_minTwinkleSeconds, _maxTwinkleSeconds) + 1);
            twinkle.Time = 0f;
        }

        private SpriteRenderer CreateChildRenderer(string name, Sprite sprite, int sortingOrder)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);

            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private void LateUpdate()
        {
            if (!_camera.orthographic) return;

            float viewHeight = _camera.orthographicSize * 2f;
            float viewWidth = viewHeight * _camera.aspect;
            float pixelWorld = viewHeight / Screen.height * _starPixelSize;
            float depth = _camera.farClipPlane - 1f;

            Vector3 cameraDelta = transform.position - _lastCameraPosition;
            _lastCameraPosition = transform.position;

            Vector2 tiles = new Vector2(
                EvenTileCount(viewWidth / pixelWorld),
                EvenTileCount(viewHeight / pixelWorld));

            bool tilesChanged = tiles != _layerTiles;
            _layerTiles = tiles;

            for (int i = 0; i < _layerRenderers.Count; i++)
            {
                Vector2 offset = _layerOffsets[i] - (Vector2)cameraDelta / pixelWorld * _layers[i].Parallax;
                offset.x = Mathf.Repeat(offset.x, k_TileSize);
                offset.y = Mathf.Repeat(offset.y, k_TileSize);
                _layerOffsets[i] = offset;

                SpriteRenderer renderer = _layerRenderers[i];
                if (tilesChanged) renderer.size = tiles * k_TileSize;

                Vector2 snapped = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
                Transform t = renderer.transform;
                t.localScale = new Vector3(pixelWorld, pixelWorld, 1f);
                t.localPosition = new Vector3(snapped.x * pixelWorld, snapped.y * pixelWorld, depth);
                t.localRotation = Quaternion.identity;
            }

            foreach (Twinkle twinkle in _twinkles)
            {
                twinkle.Time += Time.deltaTime;
                if (twinkle.Time >= twinkle.Duration) Respawn(twinkle);

                float alpha = Mathf.Sin(twinkle.Time / twinkle.Duration * Mathf.PI);
                twinkle.Renderer.color = new Color(1f, 1f, 1f, alpha);

                Transform t = twinkle.Renderer.transform;
                t.localScale = new Vector3(pixelWorld, pixelWorld, 1f);
                t.localPosition = new Vector3(
                    Snap((twinkle.ScreenPoint.x - 0.5f) * viewWidth, pixelWorld),
                    Snap((twinkle.ScreenPoint.y - 0.5f) * viewHeight, pixelWorld),
                    depth);
                t.localRotation = Quaternion.identity;
            }
        }

        private static float EvenTileCount(float viewInStarPixels)
        {
            int count = Mathf.CeilToInt(viewInStarPixels / k_TileSize) + 2;
            return count % 2 == 0 ? count : count + 1;
        }

        private static float Snap(float value, float step) => Mathf.Round(value / step) * step;
    }
}
