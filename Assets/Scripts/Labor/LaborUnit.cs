using Hydrosphere.Structures;
using Hydrosphere.Utility;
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
        [SerializeField] private JobType _assignedJob = JobType.None;
        [SerializeField] private HouseStructure _assignedHome;

        [Header("Meters")]
        [SerializeField] [Range(k_MeterMin, k_MeterMax)] private float _happiness = 1f;

        [SerializeField] private float _energy = 0;

        private bool _isExhausted;

        private LaborDefinition _definition;
        private LaborView _view;
        private LaborMovement _movement;

        // For other to read
        public LaborSpecies Species => _species;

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
            _happiness = Mathf.Clamp(value, k_MeterMin, k_MeterMax);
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

        // call via house structure
        public void SetAssignedHome(HouseStructure home)
        {
            _assignedHome = home;
        }

        public void ClearAssignedHome()
        {
            _assignedHome = null;
        }

        private void Awake()
        {
            CacheComponents();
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

            LaborSelection.Forget(this);
        }

        // Initialize may run before Awake if the GameObject is spawned inactive
        private void CacheComponents()
        {
            if (_view == null) _view = GetComponent<LaborView>();
            if (_movement == null) _movement = GetComponent<LaborMovement>();
        }
    }
}
