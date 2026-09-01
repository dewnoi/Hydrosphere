using System.Collections;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    //Auto create component when init
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class LaborUnit : MonoBehaviour
    {
        // Limit to bre remoce future when implemet labor meter
        public const float METER_MIN = 0f;
        public const float METER_MAX = 1f;

        // Returned when this labor has no value for that job
        private const int MISSING_STAT = 0;

        // Remove in future
        private const int SQUARE_TEXTURE_SIZE = 32;
        private const float ARRIVAL_DISTANCE = 0.05f;
        private const float HOVER_BRIGHTNESS = 1.35f;

        // Remove when have sprite
        private static Sprite sharedSquareSprite;

        // Declare selected and hoverd labor
        private static LaborUnit selectedLabor;
        private static LaborUnit hoveredLabor;

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private LaborSpecies species = LaborSpecies.None;
        [SerializeField] private string displayName = "Dewnoi";
        [SerializeField] private Color bodyColor = Color.white;

        [Header("Meters")]
        [SerializeField] [Range(METER_MIN, METER_MAX)] private float happiness = 1f;
        [SerializeField] [Range(METER_MIN, METER_MAX)] private float food = 1f;
        [SerializeField] [Range(METER_MIN, METER_MAX)] private float environment = 1f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float wanderRadius = 3f;
        [SerializeField] private float minPauseTime = 0.5f;
        [SerializeField] private float maxPauseTime = 2f;

        // Point to the shared data of this species, no copy per labor
        // Buff the definition and every labor of that species change at once
        private LaborDefinition definition;

        // Keep labor component after GetComponent
        private SpriteRenderer spriteRenderer;

        // Keep Position
        private Vector2 homePosition;
        private Vector2 targetPosition;

        // True after Start, so OnEnable know the position is ready
        private bool isStarted;

        // For other to read
        public static LaborUnit Selected => selectedLabor;

        public static LaborUnit Hovered => hoveredLabor;

        public LaborSpecies Species => species;

        public string DisplayName => displayName;

        public float Happiness => happiness;

        public float Food => food;

        public float Environment => environment;

        public bool IsSelected => selectedLabor == this;

        public bool IsHovered => hoveredLabor == this;

        // Clear selected labor
        public static void ClearSelection()
        {
            selectedLabor = null;
        }

        // Ask by job name, never by position
        public int GetStat(JobType job)
        {
            if (definition == null)
            {
                Debug.LogWarning($"[LaborUnit] {name} has no definition yet", this);
                return MISSING_STAT;
            }

            return definition.GetStat(job);
        }

        // Take species data from LaborCatalog, keep the reference only
        public void Initialize(LaborDefinition source)
        {
            if (source == null)
            {
                Debug.LogWarning($"[LaborUnit] {name} received null definition", this);
                EnsureVisualsReady();
                return;
            }

            definition = source;
            species = source.Species;
            displayName = source.DisplayName;
            bodyColor = source.BodyColor;

            EnsureVisualsReady();
        }

        // When to set meter 
        public void SetHappiness(float value)
        {
            happiness = Mathf.Clamp(value, METER_MIN, METER_MAX);
        }

        public void SetFood(float value)
        {
            food = Mathf.Clamp(value, METER_MIN, METER_MAX);
        }

        public void SetEnvironment(float value)
        {
            environment = Mathf.Clamp(value, METER_MIN, METER_MAX);
        }

        // Setup
        private void Awake()
        {
            EnsureVisualsReady();
        }

        // Read position in s tart and move
        private void Start()
        {
            homePosition = transform.position;
            PickNewTarget();

            isStarted = true;
            StartCoroutine(WanderRoutine());
        }

        // Unity kill the coroutine when disabled, start it again here
        // Skip before Start or homePosition is not read yet
        private void OnEnable()
        {
            if (!isStarted)
            {
                return;
            }

            StartCoroutine(WanderRoutine());
        }

        // Walk, rest, pick a new point, forever
        // Unity stop this when the object is disabled, OnEnable start it again
        private IEnumerator WanderRoutine()
        {
            while (true)
            {
                while (!HasArrived())
                {
                    StepTowardTarget();
                    yield return null;
                }

                yield return new WaitForSeconds(Random.Range(minPauseTime, maxPauseTime));

                PickNewTarget();
            }
        }

        // Clear selected labor
        private void OnDisable()
        {
            if (selectedLabor == this)
            {
                selectedLabor = null;
            }

            if (hoveredLabor == this)
            {
                hoveredLabor = null;
            }
        }

        // Hover bar
        private void OnMouseEnter()
        {
            hoveredLabor = this;
            ApplyBodyColor();
        }

        private void OnMouseExit()
        {
            if (hoveredLabor == this)
            {
                hoveredLabor = null;
            }

            ApplyBodyColor();
        }

        // Click to select labor 
        private void OnMouseDown()
        {
            selectedLabor = IsSelected ? null : this;
        }

        // Check visual 
        private void EnsureVisualsReady()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer == null)
            {
                return;
            }

            if (spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = GetSharedSquareSprite();
            }

            ApplyBodyColor();
            FitColliderToSprite();
        }

        // Brighter when mouse point 
        private void ApplyBodyColor()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = IsHovered ? bodyColor * HOVER_BRIGHTNESS : bodyColor;
        }

        // Make white square, remove when have sprite
        private static Sprite GetSharedSquareSprite()
        {
            if (sharedSquareSprite != null)
            {
                return sharedSquareSprite;
            }

            Texture2D texture = new Texture2D(SQUARE_TEXTURE_SIZE, SQUARE_TEXTURE_SIZE);
            texture.filterMode = FilterMode.Point;
            texture.hideFlags = HideFlags.HideAndDontSave;

            Color[] pixels = new Color[SQUARE_TEXTURE_SIZE * SQUARE_TEXTURE_SIZE];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();

            Rect fullRect = new Rect(0f, 0f, SQUARE_TEXTURE_SIZE, SQUARE_TEXTURE_SIZE);
            Vector2 center = new Vector2(0.5f, 0.5f);

            sharedSquareSprite = Sprite.Create(texture, fullRect, center, SQUARE_TEXTURE_SIZE);
            sharedSquareSprite.hideFlags = HideFlags.HideAndDontSave;

            return sharedSquareSprite;
        }

        // Auto added collider
        private void FitColliderToSprite()
        {
            if (spriteRenderer.sprite == null)
            {
                return;
            }

            BoxCollider2D boxCollider = GetComponent<BoxCollider2D>();

            if (boxCollider != null)
            {
                boxCollider.size = spriteRenderer.sprite.bounds.size;
            }
        }

        // Random point around home
        private void PickNewTarget()
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            targetPosition = homePosition + offset;
        }

        // MoveTowards random point, one frame worth of movement
        private void StepTowardTarget()
        {
            float step = moveSpeed * Time.deltaTime;
            transform.position = Vector2.MoveTowards(transform.position, targetPosition, step);
        }

        // Float never match exactly, so check distance instead
        private bool HasArrived()
        {
            return Vector2.Distance(transform.position, targetPosition) <= ARRIVAL_DISTANCE;
        }
    }
}