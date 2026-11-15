using Hydrosphere.GridSystem;
using Hydrosphere.Structures;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Auto create component when init
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class LaborUnit : MonoBehaviour
    {
        // Limit to be removed in the future when labor meter is implemented
        public const float k_MeterMin = 0f;
        public const float k_MeterMax = 1f;

        // Returned when this labor has no value for that job
        private const int k_MissingStat = 0;

        // Remove in future
        private const int k_SquareTextureSize = 32;
        private const float k_ArrivalDistance = 0.05f;
        private const float k_HoverBrightness = 1.35f;

        // Remove when have sprite
        private static Sprite _sharedSquareSprite;

        // Declare selected and hovered labor
        private static LaborUnit _selected;
        private static LaborUnit _hovered;

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private LaborSpecies _species;
        [SerializeField] private string _displayName = "Dewnoi";
        [SerializeField] private Color _bodyColor = Color.white;
        [SerializeField] private JobType _assignedJob = JobType.None;
        [SerializeField] private HouseStructure _assignedHome;

        [Header("Meters")]
        [SerializeField] [Range(k_MeterMin, k_MeterMax)] private float _happiness = 1f;
        [SerializeField] [Range(k_MeterMin, k_MeterMax)] private float _food = 1f;
        [SerializeField] [Range(k_MeterMin, k_MeterMax)] private float _environment = 1f;

        // Movement runs on TimeManager's game minutes
        [Header("Movement")]
        [Tooltip("World units per game minute.")]
        [SerializeField] private float _moveSpeed = 0.5f;
        [SerializeField] private float _wanderRadius = 3f;
        [Tooltip("Shortest rest between walks, in game minutes.")]
        [SerializeField] private float _minPauseTime = 2.5f;
        [Tooltip("Longest rest between walks, in game minutes.")]
        [SerializeField] private float _maxPauseTime = 3f;
        private int _lastCellY = int.MinValue;

        private LaborDefinition _definition;

        // Keep labor component after GetComponent
        private SpriteRenderer _spriteRenderer;

        // Keep Position
        private Vector2 _homePosition;
        private Vector2 _targetPosition;

        private float _pauseTimer;

        // The column this labor stands on and the height of its ground. The position alone can't tell
        // the ground from a taller column in front of it, so the labor follows its own column as it walks.
        private Vector2Int _cell;
        private int _groundHeight;
        private bool _hasCell; // False until the first update, and always without a grid

        // True while walking out of water that flowed onto this labor's cell
        private bool _isEscapingWater;
        private Vector2Int _escapeCell; // The dry cell it is walking to

        // When the whole map is under water, wait this many game minutes before searching it again
        private const float k_DrySearchRetryMinutes = 10f;
        private float _drySearchCooldown;

        // For other to read
        public static LaborUnit Selected => _selected;

        public static LaborUnit Hovered => _hovered;

        public LaborSpecies Species => _species;

        public JobType AssignedJob => _assignedJob;

        public bool IsIdle => _assignedJob == JobType.None;

        public HouseStructure AssignedHome => _assignedHome;

        public bool HasHome => _assignedHome != null;

        public string DisplayName => _displayName;

        public float Happiness => _happiness;

        public float Food => _food;

        public float Environment => _environment;

        public bool IsSelected => _selected == this;

        public bool IsHovered => _hovered == this;

        // Clear selected labor
        public static void ClearSelection()
        {
            _selected = null;
        }

        // Ask by job name
        public int GetStat(JobType job)
        {
            if (_definition == null)
            {
                Debug.LogWarning($"[LaborUnit] {name} has no definition yet", this);
                return k_MissingStat;
            }

            return _definition.GetStat(job);
        }

        // Take species data from LaborCatalog
        public void Initialize(LaborDefinition source)
        {
            if (source == null)
            {
                Debug.LogWarning($"[LaborUnit] {name} received null definition", this);
                EnsureVisualsReady();
                return;
            }

            _definition = source;
            _species = source.Species;
            _displayName = source.DisplayName;
            _bodyColor = source.BodyColor;

            EnsureVisualsReady();
        }

        // Set one meter at a time
        public void SetHappiness(float value)
        {
            _happiness = Mathf.Clamp(value, k_MeterMin, k_MeterMax);
        }

        public void SetFood(float value)
        {
            _food = Mathf.Clamp(value, k_MeterMin, k_MeterMax);
        }

        public void SetEnvironment(float value)
        {
            _environment = Mathf.Clamp(value, k_MeterMin, k_MeterMax);
        }

        public void SetAssignedJob(JobType job)
        {
            if (_definition == null)
            {
                Debug.LogWarning($"[LaborUnit] {name} definition == null", this);
                return; 
            }

            if ( job == JobType.None )
            {
                Debug.LogWarning($"[LaborUnit] {name} was assigned none job", this);
                return;
            }

            if (GetStat(job) == 0)
            {
                Debug.LogWarning($"[LaborUnit] {name} don't have {job} in table or 0 in table", this);
                return;
            }

            _assignedJob = job;
        }

        public void ClearAssignedJob()
        {
            _assignedJob = JobType.None;
        }

        // call via house structure
        public void SetAssignedHome(HouseStructure home)
        {
            _assignedHome = home;
        }

        public void ClearAssignedHome()
        {
            _assignedHome = null;
        }

        // Setup
        private void Awake()
        {
            EnsureVisualsReady();
        }

        // Join the registry, the manager walk us every frame
        private void OnEnable()
        {
            if (LaborManager.Instance != null)
            {
                LaborManager.Instance.Register(this);
            }
        }

        // Read position in Start and move
        private void Start()
        {
            _homePosition = transform.position;

            PickNewTarget();
        }

        public void UpdatePosition (float deltaTime)
        {
            // Water can flow onto the cell a labor stands on. Then it walks out to dry ground first,
            // since normal wandering refuses every step into water and the labor would be stuck.
            if (_isEscapingWater || (TryFollowCell(out ColumnHeights heights) && heights.IsFlooded))
            {
                EscapeWater(deltaTime);
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= deltaTime;
                return;
            }

            StepTowardTarget(deltaTime);

            if (!HasArrived())
            {
                return;
            }

            _pauseTimer = Random.Range(_minPauseTime, _maxPauseTime);
            PickNewTarget();
        }

        // Clear selected labor
        private void OnDisable()
        {
            if (LaborManager.Instance != null)
            {
                LaborManager.Instance.Unregister(this);
            }

            if (_selected == this)
            {
                _selected = null;
            }

            if (_hovered == this)
            {
                _hovered = null;
            }
        }

        // Hover bar
        private void OnMouseEnter()
        {
            _hovered = this;
            ApplyBodyColor();
        }

        private void OnMouseExit()
        {
            if (_hovered == this)
            {
                _hovered = null;
            }

            ApplyBodyColor();
        }

        // Click to select labor
        private void OnMouseDown()
        {
            if (GameInput.IsBlocked) return;

            _selected = IsSelected ? null : this;
        }

        // Check visual
        private void EnsureVisualsReady()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_spriteRenderer == null)
            {
                return;
            }

            if (_definition != null && _definition.Sprite != null)
            {
                _spriteRenderer.sprite = _definition.Sprite;
                _spriteRenderer.sortingLayerName = _definition.SortingLayer;
            }
            else if (_spriteRenderer.sprite == null)
            {
                _spriteRenderer.sprite = GetSharedSquareSprite();
            }

            ApplyBodyColor();
            FitColliderToSprite();
        }

        // Brighter when mouse point
        // Real sprite keep its own color, only the placeholder square is tinted
        private void ApplyBodyColor()
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            if (_spriteRenderer.sprite != null)
            {
                return;
            }
            
            _spriteRenderer.color = IsHovered ? _bodyColor * k_HoverBrightness : _bodyColor;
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

        // Random point around home
        private void PickNewTarget()
        {
            Vector2 offset = Random.insideUnitCircle * _wanderRadius;
            _targetPosition = _homePosition + offset;
        }

        // MoveTowards random point, stop when the next step leaves the map or the level it walks on
        private void StepTowardTarget(float deltaTime)
        {
            float step = _moveSpeed * deltaTime;
            Vector2 next = Vector2.MoveTowards(transform.position, _targetPosition, step);

            if (_hasCell)
            {
                Vector2Int nextCell = LaborManager.Instance.GetCellAt(next, _groundHeight);

                if (nextCell != _cell)
                {
                    if (!LaborManager.Instance.CanStepInto(nextCell, _groundHeight))
                    {
                        _targetPosition = transform.position;
                        return;
                    }

                    _cell = nextCell;
                }
            }

            transform.position = next;

            UpdateSortingOrder(_cell.y);
        }

        private void UpdateSortingOrder(int cellY)
        {
            if (cellY == _lastCellY)
            {
                return;
            }

            _lastCellY = cellY;
            _spriteRenderer.sortingOrder = SortingOrders.FromCellY(cellY);
        }

        // Finds the column under the labor the first time. After that, keeps the labor on top of that
        // column when the ground there is dug or built up. Gives the column's heights; false without a grid.
        private bool TryFollowCell(out ColumnHeights heights)
        {
            heights = default;

            LaborManager manager = LaborManager.Instance;
            if (manager == null) return false;

            if (!_hasCell)
            {
                if (!manager.TryPlaceOnGround(transform.position, out _cell, out Vector2 standPosition))
                {
                    return false;
                }

                _hasCell = true;
                _groundHeight = manager.GetColumnHeights(_cell).Ground;
                transform.position = standPosition;
                UpdateSortingOrder(_cell.y);
            }

            heights = manager.GetColumnHeights(_cell);

            if (heights.Ground != _groundHeight)
            {
                _groundHeight = heights.Ground;
                transform.position = manager.GetCellCenter(_cell);
                _targetPosition = transform.position;
                _homePosition = transform.position; // Same reason as after escaping water
            }

            return true;
        }

        // Walks straight to the nearest dry cell, through the water, and stands on it when it arrives.
        // If the whole map is under water it waits, and only searches again after a cooldown.
        private void EscapeWater(float deltaTime)
        {
            LaborManager manager = LaborManager.Instance;

            if (!_isEscapingWater)
            {
                if (_drySearchCooldown > 0f)
                {
                    _drySearchCooldown -= deltaTime;
                    return;
                }

                if (!manager.TryFindNearestDryCell(_cell, out _escapeCell))
                {
                    _drySearchCooldown = k_DrySearchRetryMinutes;
                    return;
                }

                _targetPosition = manager.GetCellCenter(_escapeCell);
                _isEscapingWater = true;
                _pauseTimer = 0f;
            }

            transform.position = Vector2.MoveTowards(transform.position, _targetPosition, _moveSpeed * deltaTime);

            if (!HasArrived())
            {
                // Still on the way: only the draw order follows the labor
                UpdateSortingOrder(manager.GetCellAt(transform.position, _groundHeight).y);
                return;
            }

            // The dry cell can be on another level, so take its column and height from the cell itself
            _cell = _escapeCell;
            _groundHeight = manager.GetColumnHeights(_cell).Ground;
            _isEscapingWater = false;

            // Wander around here from now on. The old home can be on a level the labor can't walk back to,
            // and it would keep heading for the ledge.
            _homePosition = transform.position;
            UpdateSortingOrder(_cell.y);
        }

        // Check distance
        private bool HasArrived()
        {
            return Vector2.Distance(transform.position, _targetPosition) <= k_ArrivalDistance;
        }

    }
}