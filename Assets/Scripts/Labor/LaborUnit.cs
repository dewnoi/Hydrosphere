using Hydrosphere.Structures;
using Hydrosphere.Utility;
using System.Linq;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Normal: works freely. Overworked: still works but loses happiness. Exhausted: cannot work until recharged
    public enum LaborEnergyZone
    {
        Normal,
        Overworked,
        Exhausted
    }

    public enum LaborLeaveReason
    {
        Unhappy,
        NoHouse
    }

    public enum LaborType
    {
        Wild,
        Labor
    }

    [RequireComponent(typeof(LaborView))]
    [RequireComponent(typeof(LaborMovement))]
    public class LaborUnit : MonoBehaviour
    {
        // Limit to be removed in the future when labor meter is implemented
        public const float k_MeterMin = 0f;
        public const float k_MeterMax = 1f;
        public const float k_DefaultMaxEnergy = 100f;

        // Returned when this labor has no value for that job
        private const int k_MissingStat = 0;

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private LaborSpecies _species;
        [SerializeField] private string _displayName = "Dewnoi";
        [SerializeField] private LaborType _type = LaborType.Wild;
        [Tooltip("Never turns wild (unhappy or houseless).")]
        [SerializeField] private bool _isPermanent = false;
        [SerializeField] private JobType _assignedJob = JobType.None;
        [SerializeField] private HouseStructure _assignedHome;

        [Header("Meters")]
        [SerializeField] [Range(k_MeterMin, k_MeterMax)] private float _happiness = 1f;

        [SerializeField] private float _energy = 0;

        private bool _isExhausted;

        // Game days in a row at 0 happiness
        private int _unhappyDays;

        // The house that really lists us, to spot Assigned Home changed in the Inspector during play
        private HouseStructure _knownHome;

        // Type that SetType really applied, to spot Type changed in the Inspector during play
        private LaborType _appliedType;

        private LaborDefinition _definition;
        private LaborView _view;
        private LaborMovement _movement;

        // For other to read
        public LaborSpecies Species => _species;

        public LaborType Type => _type;

        public bool IsLabor => _type == LaborType.Labor;

        public bool IsWild => _type == LaborType.Wild;

        public LaborDefinition Definition => _definition;

        public bool IsPermanent => _isPermanent;

        public int UnhappyDays => _unhappyDays;

        public event System.Action<LaborUnit, float, float> OnHappinessChanged;

        public JobType AssignedJob => _assignedJob;

        public bool IsIdle => _assignedJob == JobType.None;

        public HouseStructure AssignedHome => _assignedHome;

        public bool HasHome => _assignedHome != null;

        public string DisplayName => _displayName;

        public float Happiness => _happiness;

        public float Energy => _energy;

        public float EnergyFraction => MaxEnergy > 0f ? _energy / MaxEnergy : 0f;

        public LaborEnergyZone EnergyZone
        {
            get
            {
                if (_isExhausted) return LaborEnergyZone.Exhausted;
                return _energy <= OverworkThreshold ? LaborEnergyZone.Overworked : LaborEnergyZone.Normal;
            }
        }

        public bool CanWork => !_isExhausted;

        // Set by LaborSchedule
        public LaborRestState RestState { get; internal set; } = LaborRestState.Awake;

        public float MaxEnergy => _definition != null ? _definition.MaxEnergy : k_DefaultMaxEnergy;

        private float OverworkThreshold => MaxEnergy * LaborManager.Instance.OverworkThresholdFraction;

        public LaborView View => _view;

        public LaborMovement Movement => _movement;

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
            CacheComponents();

            if (source == null)
            {
                Debug.LogWarning($"[LaborUnit] {name} received null definition", this);
                _view.Apply(null);
                return;
            }

            _definition = source;
            _species = source.Species;
            _displayName = source.DisplayName;
            _energy = MaxEnergy;
            _isExhausted = false;

            _view.Apply(source);
        }

        // Set one meter at a time
        public void SetHappiness(float value)
        {
            float previous = _happiness;
            _happiness = Mathf.Clamp(value, k_MeterMin, k_MeterMax);
            if (!Mathf.Approximately(previous, _happiness)) OnHappinessChanged?.Invoke(this, previous, _happiness);

            if (_happiness > k_MeterMin) _unhappyDays = 0;
        }

        // Once per game day from LaborManager
        public void CountUnhappyDay(int daysBeforeLeaving)
        {
            if (!IsLabor || _happiness > k_MeterMin) return;

            _unhappyDays++;
            if (_isPermanent || _unhappyDays < daysBeforeLeaving) return;

            Debug.Log($"[LaborUnit] {_displayName} was unhappy for {_unhappyDays} days and went wild", this);
            TurnWild(LaborLeaveReason.Unhappy);
        }

        public void SpendEnergy(float amount)
        {
            if (amount <= 0f) return;

            _energy = Mathf.Max(0f, _energy - amount);
            if (_energy <= 0f) _isExhausted = true;
        }

        public void AddEnergy(float amount)
        {
            if (amount <= 0f) return;

            _energy = Mathf.Min(MaxEnergy, _energy + amount);
            if (_isExhausted && _energy > OverworkThreshold) _isExhausted = false;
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

        // Wild gets the recruit popup, Labor joins the work pool
        public void SetType(LaborType type)
        {
            if (_appliedType == type)
            {
                _type = type;
                return;
            }

            _type = type;
            _appliedType = type;

            if (type == LaborType.Wild) LeaveColony();
            else JoinColony();

            RefreshTypeComponents();
        }

        // Leaves the colony; listeners get the reason
        private void TurnWild(LaborLeaveReason reason)
        {
            SetType(LaborType.Wild);
            LaborManager.Instance?.RaiseLaborLeft(this, reason);
        }

        // Fresh start when re-recruited
        private void JoinColony()
        {
            _happiness = k_MeterMax;
            _energy = MaxEnergy;
            _isExhausted = false;
            _unhappyDays = 0;
        }

        // Lost its house: another house with room, otherwise wild
        public void OnHouseLost(HouseStructure lostHouse)
        {
            if (!IsLabor) return;

            if (_assignedHome == lostHouse) ClearAssignedHome();

            if (RestState != LaborRestState.Awake)
            {
                _movement.Stop();
                LaborManager.Instance?.Schedule?.Wake(this);
            }

            HouseStructure newHome = LaborRecruitment.FindHouseWithRoom(_species, lostHouse);
            if (newHome != null && newHome.AddOccupant(this))
            {
                Debug.Log($"[LaborUnit] {_displayName} lost its house, moved to {newHome.name}", this);
                return;
            }

            if (_isPermanent)
            {
                Debug.Log($"[LaborUnit] {_displayName} lost its house, stays as homeless (permanent)", this);
                return;
            }

            Debug.Log($"[LaborUnit] {_displayName} lost its house with no room anywhere and went wild", this);
            TurnWild(LaborLeaveReason.NoHouse);
        }

        // Turned wild
        private void LeaveColony()
        {
            LaborManager manager = LaborManager.Instance;
            if (manager != null)
            {
                manager.Jobs?.OnWorkerRemoved(this);
                manager.Schedule?.Wake(this);
            }

            ClearAssignedJob();
            _movement.Stop();
            if (_assignedHome != null) _assignedHome.RemoveOccupant(this);
            ClearAssignedHome();
        }

        private void RefreshTypeComponents()
        {
            // One popup target per type
            WildRecruitTarget wildTarget = GetComponent<WildRecruitTarget>();
            if (IsWild && wildTarget == null) gameObject.AddComponent<WildRecruitTarget>();
            else if (!IsWild && wildTarget != null) Destroy(wildTarget);

            LaborPopupTarget laborTarget = GetComponent<LaborPopupTarget>();
            if (IsLabor && laborTarget == null) gameObject.AddComponent<LaborPopupTarget>();
            else if (!IsLabor && laborTarget != null) Destroy(laborTarget);
        }

        // call via house structure
        public void SetAssignedHome(HouseStructure home)
        {
            _assignedHome = home;
            _knownHome = home;
        }

        public void ClearAssignedHome()
        {
            _assignedHome = null;
            _knownHome = null;
        }

        public void MoveToHouse(HouseStructure house)
        {
            if (house == null || house == _assignedHome) return;

            if (RestState != LaborRestState.Awake)
            {
                LaborManager.Instance?.Schedule?.Wake(this);
                _movement.Stop();
            }

            house.AddOccupant(this);
        }

        private void Awake()
        {
            _appliedType = _type;
            CacheComponents();
            RefreshTypeComponents();
        }


        // For debuging switching labor type purpose
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Application.isPlaying || _type == _appliedType) return;

            LaborType requested = _type;
            _type = _appliedType;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null) SetType(requested);
            };
        }
#endif

        private void Start()
        {
            // In the scene from the start, OnEnable may run before LaborManager's Awake
            LaborManager.Instance?.Register(this);

            // Placed in the scene, not by LaborPopulation
            if (_definition == null)
            {
                float happiness = _happiness;
                Initialize(LaborCatalog.Get(_species));
                _happiness = happiness;
            }

            if (_assignedHome == null || _assignedHome.Occupants.Contains(this)) return;

            if (!IsLabor)
            {
                Debug.LogWarning($"[LaborUnit] {name} is Wild but has a home set, ignored", this);
                ClearAssignedHome();
                return;
            }

            if (_assignedHome.IsPlaced) _assignedHome.ClaimOccupant(this);
        }

        // Join the registry, the manager walk us every frame
        private void OnEnable()
        {
            if (LaborManager.Instance != null)
            {
                LaborManager.Instance.Register(this);
            }
        }

        private void OnDisable()
        {
            if (LaborManager.Instance != null)
            {
                LaborManager.Instance.Unregister(this);
            }
        }

        // Initialize may run before Awake if the GameObject is spawned inactive
        private void CacheComponents()
        {
            if (_view == null) _view = GetComponent<LaborView>();
            if (_movement == null) _movement = GetComponent<LaborMovement>();
        }
    }
}
