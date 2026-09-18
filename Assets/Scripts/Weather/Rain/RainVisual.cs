using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Weather.Rain
{
    // Builds rain particles at runtime and keeps them fitted to the camera view.
    [RequireComponent(typeof(Camera))]
    public class RainVisual : MonoBehaviour
    {
        private const string k_ParticlesObjectName = "RainParticles";
        private const string k_MaterialProbeObjectName = "RainMaterialProbe";
        private const string k_MissingManagerWarning = "RainVisual: no RainManager found in the scene.";
        private const string k_PerspectiveWarning = "RainVisual: expects an orthographic camera.";
        private const int k_GeneratedSpriteSize = 4;
        private const float k_MinEmitterWidth = 0.01f;
        private const float k_EmitterThickness = 0.1f;
        private const float k_NearClipOffset = 0.5f;

        [Header("Drops")]
        // Optional. When empty, a plain white sprite is generated and stretched into streaks.
        [SerializeField] private Sprite _dropSprite;
        [SerializeField] private Color _dropColor = new Color(0.8f, 0.87f, 1f, 0.6f);
        [SerializeField] private float _dropSize = 0.08f;
        [SerializeField] private float _fallSpeed = 20f;
        [SerializeField] private float _windSpeed = -3f;
        [SerializeField] private float _stretchLength = 0.03f;
        [SerializeField] private float _dropsPerSecondPerIntensity = 20f;
        [SerializeField] private int _maxDrops = 6000;

        [Tooltip("How far past the screen edge rain is emitted, as a fraction of the view. " +
                 "0.5 covers half a screen extra on every side, so panning does not outrun " +
                 "the drops that are already falling. Raise it if the edges still look bare.")]
        [SerializeField] private float _viewMarginFraction = 0.5f;

        [Header("Sorting")]
        [Tooltip("Order within the Weather sorting layer. The layer itself is fixed, so this " +
                 "only matters once other weather effects are drawn alongside the rain.")]
        [SerializeField] private int _dropSortingOrder = 100;

        private Camera _camera;
        private RainManager _rainManager;
        private Sprite _whiteSprite;
        private ParticleSystem _particles;

        // Kept so emission can be recalculated when the camera moves or zooms.
        private float _currentIntensity;
        private float _emitterWidthRatio = 1f;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (!_camera.orthographic)
            {
                Debug.LogWarning(k_PerspectiveWarning);
            }

            Sprite dropSprite = _dropSprite;
            if (dropSprite == null)
            {
                _whiteSprite = CreateWhiteSprite();
                dropSprite = _whiteSprite;
            }

            _particles = CreateParticles(GetDefaultSpriteMaterial(), dropSprite);
            FitToCamera();
        }

        private void Start()
        {
            _rainManager = RainManager.Instance;
            if (_rainManager == null)
            {
                Debug.LogWarning(k_MissingManagerWarning);
                return;
            }

            _rainManager.RainStarted += RainManager_RainStarted;
            _rainManager.RainStopped += RainManager_RainStopped;

            // Catch up if rain began before this component subscribed.
            if (_rainManager.IsRaining)
            {
                RainManager_RainStarted(_rainManager.CurrentRainfall);
            }
        }

        private void OnDestroy()
        {
            if (_rainManager != null)
            {
                _rainManager.RainStarted -= RainManager_RainStarted;
                _rainManager.RainStopped -= RainManager_RainStopped;
            }

            // Generated assets are not cleaned up automatically.
            if (_whiteSprite != null)
            {
                Destroy(_whiteSprite.texture);
                Destroy(_whiteSprite);
            }
        }

        // Runs after camera movement or zoom so the rain always covers the view.
        private void LateUpdate()
        {
            FitToCamera();
        }

        private void RainManager_RainStarted(Rainfall rainfall)
        {
            _currentIntensity = rainfall.Intensity;
            ApplyEmissionRate();

            _particles.Play();
        }

        /* Emission is spread over the whole emitter, so a wider emitter with the same rate
         * would thin the rain out. Scaling by the width keeps the drops on screen as dense
         * however far past the edge the emitter reaches.
         */
        private void ApplyEmissionRate()
        {
            ParticleSystem.EmissionModule emission = _particles.emission;
            emission.rateOverTime = _currentIntensity * _dropsPerSecondPerIntensity * _emitterWidthRatio;
        }

        private void RainManager_RainStopped(Rainfall rainfall)
        {
            _currentIntensity = 0f;

            // Stop emitting only, so drops already falling finish naturally.
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void FitToCamera()
        {
            float viewHeight = _camera.orthographicSize * 2f;
            float viewWidth = viewHeight * _camera.aspect;
            float localZ = _camera.nearClipPlane + k_NearClipOffset;

            /* Drops simulate in world space, so the ones already falling stay put when the
             * camera pans. Emitting well past the screen edge is what stops a pan from
             * arriving somewhere no rain was ever emitted.
             */
            float marginX = viewWidth * _viewMarginFraction;
            float marginY = viewHeight * _viewMarginFraction;

            // Long enough to fall across the covered band, not just the visible one.
            float lifetime = (viewHeight + marginY * 2f) / _fallSpeed;
            float drift = _windSpeed * lifetime;

            ParticleSystem.MainModule main = _particles.main;
            main.startLifetime = lifetime;

            float emitterWidth = viewWidth + marginX * 2f + Mathf.Abs(drift);

            ParticleSystem.ShapeModule shape = _particles.shape;
            shape.scale = new Vector3(emitterWidth, k_EmitterThickness, k_EmitterThickness);

            _particles.transform.localPosition = new Vector3(-drift * 0.5f, viewHeight * 0.5f + marginY, localZ);

            _emitterWidthRatio = viewWidth > k_MinEmitterWidth ? emitterWidth / viewWidth : 1f;
            ApplyEmissionRate();
        }

        // A new SpriteRenderer receives the render pipeline's default sprite material,
        // so borrowing it avoids a Shader.Find that could fail in builds.
        private static Material GetDefaultSpriteMaterial()
        {
            GameObject probeObject = new GameObject(k_MaterialProbeObjectName);
            Material material = probeObject.AddComponent<SpriteRenderer>().sharedMaterial;
            Destroy(probeObject);
            return material;
        }

        private ParticleSystem CreateParticles(Material material, Sprite dropSprite)
        {
            GameObject particlesObject = new GameObject(k_ParticlesObjectName);
            particlesObject.transform.SetParent(transform, false);

            ParticleSystem particles = particlesObject.AddComponent<ParticleSystem>();
            // A new ParticleSystem starts playing; stop it so modules can be configured.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            main.startSize = _dropSize;
            main.startColor = _dropColor;
            main.maxParticles = _maxDrops;
            main.gravityModifier = 0f;
            // World space keeps falling drops in place when the camera pans.
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = _windSpeed;
            velocity.y = -_fallSpeed;
            velocity.z = 0f;

            ParticleSystem.TextureSheetAnimationModule textureSheet = particles.textureSheetAnimation;
            textureSheet.enabled = true;
            textureSheet.mode = ParticleSystemAnimationMode.Sprites;
            textureSheet.AddSprite(dropSprite);

            ParticleSystemRenderer particleRenderer = particlesObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = material;
            // Stretch along velocity so each drop reads as a streak.
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.velocityScale = _stretchLength;
            particleRenderer.lengthScale = 1f;
            // Taken by ID from the shared list, so a renamed layer is a compile error, not a typo.
            particleRenderer.sortingLayerID = SortingLayers.WeatherLayerId;
            particleRenderer.sortingOrder = _dropSortingOrder;

            return particles;
        }

        private static Sprite CreateWhiteSprite()
        {
            int pixelCount = k_GeneratedSpriteSize * k_GeneratedSpriteSize;
            Color32[] pixels = new Color32[pixelCount];
            for (int i = 0; i < pixelCount; i++)
            {
                pixels[i] = Color.white;
            }

            Texture2D texture = new Texture2D(k_GeneratedSpriteSize, k_GeneratedSpriteSize, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply();

            // Pixels-per-unit equals the size, so the sprite is exactly 1 world unit.
            Rect rect = new Rect(0f, 0f, k_GeneratedSpriteSize, k_GeneratedSpriteSize);
            return Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), k_GeneratedSpriteSize);
        }
    }
}