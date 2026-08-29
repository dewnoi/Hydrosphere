using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    //Auto create component when init
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class Labor : MonoBehaviour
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
        private static Labor selectedLabor;
        private static Labor hoveredLabor;

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private LaborSpecies species = LaborSpecies.None;
        [SerializeField] private string laborName = "Dewnoi";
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

        // Stat of this labor, copied from LaborCatalog on Initialize
        // Not serialized, so it does not show in Inspector
        private readonly Dictionary<JobType, int> stats = new Dictionary<JobType, int>();

        // Keep labor component after GetComponent
        private SpriteRenderer spriteRenderer;

        // Keep Position
        private Vector2 homePosition;
        private Vector2 targetPosition;

        // Delay time before move
        private float pauseTimer;

        // For other to read
        public static Labor Selected => selectedLabor;

        public static Labor Hovered => hoveredLabor;

        public LaborSpecies Species => species;

        public string LaborName => laborName;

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
            if (stats.TryGetValue(job, out int value))
            {
                return value;
            }

            Debug.LogWarning($"[Labor] {name} has no stat for job {job}", this);
            return MISSING_STAT;
        }

        // Take species data from LaborCatalog
        public void Initialize(LaborStats source)
        {
            if (source == null)
            {
                Debug.LogWarning($"[Labor] {name} received null stats", this);
                ensureVisualsReady();
                return;
            }

            species = source.Species;
            laborName = source.DisplayName;
            bodyColor = source.BodyColor;

            ensureVisualsReady();
            applyStats(source);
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
            ensureVisualsReady();
        }

        // Read position in s tart and move
        private void Start()
        {
            homePosition = transform.position;
            pickNewTarget();
        }

        // For move and stop
        private void Update()
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                return;
            }

            moveTowardTarget();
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
            applyBodyColor();
        }

        private void OnMouseExit()
        {
            if (hoveredLabor == this)
            {
                hoveredLabor = null;
            }

            applyBodyColor();
        }

        // Click to select labor 
        private void OnMouseDown()
        {
            selectedLabor = IsSelected ? null : this;
        }

        // Check visual 
        private void ensureVisualsReady()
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
                spriteRenderer.sprite = getSharedSquareSprite();
            }

            applyBodyColor();
            fitColliderToSprite();
        }

        // Brighter when mouse point 
        private void applyBodyColor()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = IsHovered ? bodyColor * HOVER_BRIGHTNESS : bodyColor;
        }

        // Make white square, remove when have sprite
        private static Sprite getSharedSquareSprite()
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
        private void fitColliderToSprite()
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

        // Apply stat
        private void applyStats(LaborStats source)
        {
            stats.Clear();

            foreach (KeyValuePair<JobType, int> entry in source.Stats)
            {
                stats[entry.Key] = entry.Value;
            }
        }

        // Random point around home
        private void pickNewTarget()
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            targetPosition = homePosition + offset;
        }

        // MoveTowards random point
        private void moveTowardTarget()
        {
            Vector2 currentPosition = transform.position;
            float step = moveSpeed * Time.deltaTime;

            transform.position = Vector2.MoveTowards(currentPosition, targetPosition, step);

            if (Vector2.Distance(currentPosition, targetPosition) > ARRIVAL_DISTANCE)
            {
                return;
            }

            pauseTimer = Random.Range(minPauseTime, maxPauseTime);
            pickNewTarget();
        }
    }
}