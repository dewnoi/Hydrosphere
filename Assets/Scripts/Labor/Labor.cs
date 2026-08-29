using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    //Auto create component when init
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class Labor : MonoBehaviour
    {
        // Limit to meter remove future when implemet labor meter
        public const float METER_MIN = 0f;
        public const float METER_MAX = 1f;

        // Remove in future
        private const int SQUARE_TEXTURE_SIZE = 32;
        private const float ARRIVAL_DISTANCE = 0.05f;
        private const float HOVER_BRIGHTNESS = 1.35f;
       
        // Remove when have sprite
        private static Sprite sharedSquareSprite;

        // Declare selected and hoverd animal 
        private static Labor selectedLabor;
        private static Labor hoveredLabor;

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private AnimalSpecies species = AnimalSpecies.None;
        [SerializeField] private string laborName = "Dewnoi";
        [SerializeField] private Color bodyColor = Color.white;

        [Header("Meters")]
        [SerializeField] [Range(METER_MIN, METER_MAX)] private float happiness = 1f;
        [SerializeField] [Range(METER_MIN, METER_MAX)] private float food = 1f;
        [SerializeField] [Range(METER_MIN, METER_MAX)] private float environment = 1f;

        [Header("Stats")]
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int survey = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int farm = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int gather = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int chopWood = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int dig = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int construct = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int craft = 1;
        [SerializeField] [Range(AnimalStats.MIN_PROFICIENCY, AnimalStats.MAX_PROFICIENCY)] private int maintain = 1;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float wanderRadius = 3f;
        [SerializeField] private float minPauseTime = 0.5f;
        [SerializeField] private float maxPauseTime = 2f;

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

        public AnimalSpecies Species => species;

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

        // To get stat of this labor
        public int[] GetStats()
        {
            return new[] { survey, farm, gather, chopWood, dig, construct, craft, maintain };
        }

        // Take species data from AnimalCatalog and setup visual
        public void Initialize(AnimalStats stats)
        {
            if (stats == null)
            {
                Debug.LogWarning($"[Labor] {name} received null stats", this);
                ensureVisualsReady();
                return;
            }

            species = stats.Species;
            laborName = stats.DisplayName;
            bodyColor = stats.BodyColor;

            ensureVisualsReady();
            applyStats(stats.ToArray());
        }

        // Clamp here so bad value from outside cannot get in
        public void SetMeters(float newHappiness, float newFood, float newEnvironment)
        {
            happiness = Mathf.Clamp(newHappiness, METER_MIN, METER_MAX);
            food = Mathf.Clamp(newFood, METER_MIN, METER_MAX);
            environment = Mathf.Clamp(newEnvironment, METER_MIN, METER_MAX);
        }

        // Setup look first, before anything else run
        private void Awake()
        {
            ensureVisualsReady();
        }

        // Read position in Start not Awake, spawner need to move us first
        private void Start()
        {
            homePosition = transform.position;
            pickNewTarget();
        }

        // Two state only
        private void Update()
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                return;
            }

            moveTowardTarget();
        }

        // Clear labor when labor disable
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

        // On hover labor
        private void OnMouseEnter()
        {
            hoveredLabor = this;
            applyBodyColor();
        }

        // When not hover
        private void OnMouseExit()
        {
            if (hoveredLabor == this)
            {
                hoveredLabor = null;
            }

            applyBodyColor();
        }

        // Click to select/unselect
        private void OnMouseDown()
        {
            selectedLabor = IsSelected ? null : this;
        }

        // Check sprite renderer and sprite pic (now a square)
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

        // Brighter when mouse point at it
        private void applyBodyColor()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = IsHovered ? bodyColor * HOVER_BRIGHTNESS : bodyColor;
        }

        // Remove when have sprite
        // Make white square once and share it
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

        // Function to apply stat
        private void applyStats(int[] values)
        {
            if (values == null || values.Length != AnimalStats.JOB_COUNT)
            {
                return;
            }

            survey = values[0];
            farm = values[1];
            gather = values[2];
            chopWood = values[3];
            dig = values[4];
            construct = values[5];
            craft = values[6];
            maintain = values[7];
        }

        // Random point around home
        private void pickNewTarget()
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            targetPosition = homePosition + offset;
        }

        // MoveTowards 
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