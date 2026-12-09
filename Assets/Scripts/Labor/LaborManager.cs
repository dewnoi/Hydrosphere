using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Calendar;
using System.Collections.Generic;
using Hydrosphere.GridSystem;
using UnityEngine.InputSystem;
using Hydrosphere.UI;
using Hydrosphere.Structures;

namespace Hydrosphere.Labor
{
    public class LaborManager : MonoBehaviour
    {
        public const float k_DefaultOverworkThresholdFraction = 0.3f;

        // as for now i set 2 as baseline ( 0 cant, 1 bad, 2 avg, 3 good, 4 very good, 5 best)
        private const float k_ProficiencyBaseline = 2f;

        private const float k_MinHappinessSpeed = 0.01f;

        private const float k_FullSpeedThreshold = 0.999f;

        private static LaborManager _instance;

        // Drag GridManager here
        [SerializeField] private GridManager _grid;

        [Header("Energy")]
        [Tooltip("Share of a labor's max energy (set per species in LaborDefinition). At or below it the labor is Overworked: it still works but loses happiness.")]
        [SerializeField] [Range(0f, 1f)] private float _overworkThresholdFraction = k_DefaultOverworkThresholdFraction;
        [Tooltip("Happiness points (0-100) lost per game hour of work while Overworked.")]
        [SerializeField] [Min(0f)] private float _overworkHappinessLossPerHour = 5f;

        [Header("Night")]
        [SerializeField] [Range(0, 23)] private int _nightStartHour = 21;
        [SerializeField] [Range(0, 23)] private int _nightEndHour = 5;
        [Tooltip("Energy per game hour while sleeping inside its house.")]
        [SerializeField] [Min(0f)] private float _homeRechargePerHour = 12f;
        [Tooltip("Energy per game hour while sleeping outside: house flooded or out of reach")]
        [SerializeField] [Min(0f)] private float _outsideRechargePerHour = 4f;

        [Header("Night shift")]
        [Tooltip("Labor keep taking jobs at night. Toggle in play with Keybinds.ToggleNightShift.")]
        [SerializeField] private bool _nightShift = false;
        [Tooltip("Energy cost multiplier for work done at night.")]
        [SerializeField] [Min(1f)] private float _nightEnergyMultiplier = 1.5f;
        [Tooltip("Happiness points (0-100) lost per game hour of work at night.")]
        [SerializeField] [Min(0f)] private float _nightShiftHappinessLossPerHour = 5f;

        [Header("Happiness")]
        [Tooltip("Work speed multiplier by happiness (0-1). Default: x0.5 at 0%, x1 from 50%. Energy cost is not affected.")]
        [SerializeField] private AnimationCurve _happinessSpeedCurve = new AnimationCurve(
            new Keyframe(0f, 0.5f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1f));

        [Header("Housing")]
        [SerializeField] private bool _assignHomelessAtStart = true;

        [Header("Leaving")]
        [Tooltip("Game days in a row at 0 happiness before a labor turns wild. Permanent labor never leaves.")]
        [SerializeField] [Min(1)] private int _unhappyDaysBeforeLeaving = 5;

        [Header("Debug")]
        [Tooltip("Draw the path from the selected labor to the mouse. Turn Gizmos on in the Game view.")]
        [SerializeField] private bool _drawPathPreview = true;

        // Every unit alive
        private readonly List<LaborUnit> _units = new List<LaborUnit>();

        private readonly List<LaborUnit> _availableBuffer = new List<LaborUnit>();
        private readonly List<Vector2Int> _previewPath = new List<Vector2Int>();

        private LaborNavigation _navigation;
        private LaborPathfinder _pathfinder;
        private LaborJobQueue _jobs;
        private LaborSchedule _schedule;
        private bool _subscribedToDay;
        private bool _startHomesAssigned;

        private bool _dayPending;

        // Hook for later events (rebel, notifications): a labor turned wild and why
        public event System.Action<LaborUnit, LaborLeaveReason> OnLaborLeft;

        // For other to read
        public static LaborManager Instance => _instance;

        public bool IsStarted { get; private set; }

        public int Count => _units.Count;

        public IReadOnlyList<LaborUnit> AllUnits => _units;

        // Walk rules and path search, shared by every labor
        public LaborNavigation Navigation => _navigation;

        public LaborPathfinder Pathfinder => _pathfinder;

        // Jobs waiting for or being done by labor
        public LaborJobQueue Jobs => _jobs;

        public LaborSchedule Schedule => _schedule;

        public float OverworkThresholdFraction => _overworkThresholdFraction;

        public float OverworkHappinessLossPerHour => _overworkHappinessLossPerHour;

        public int NightStartHour => _nightStartHour;

        public int NightEndHour => _nightEndHour;

        public float HomeRechargePerHour => _homeRechargePerHour;

        public float OutsideRechargePerHour => _outsideRechargePerHour;

        public float NightEnergyMultiplier => _nightEnergyMultiplier;

        public float NightShiftHappinessLossPerHour => _nightShiftHappinessLossPerHour;

        public int UnhappyDaysBeforeLeaving => _unhappyDaysBeforeLeaving;

        public bool NightShift => _nightShift;

        public bool IsNight => _schedule != null && _schedule.IsNight;

        public bool IsAsleepForJobs => IsNight && !_nightShift;

        public string WaitingForMorningText => IsAsleepForJobs ? $"Labor are asleep · starts at {_nightEndHour:00}:00" : null;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;

            // In Awake so other scripts can use Navigation in their Start
            if (_grid == null)
            {
                _grid = FindFirstObjectByType<GridManager>();

                if (_grid != null)
                {
                    Debug.LogWarning("[LaborManager] grid not linked, found one in the scene", this);
                }
            }

            _navigation = new LaborNavigation(_grid);
            _pathfinder = new LaborPathfinder(_navigation);
            _jobs = new LaborJobQueue(this);
            _schedule = new LaborSchedule(this);
        }

        private void Start()
        {
            if (_grid == null)
            {
                Debug.LogWarning("[LaborManager] no GridManager, labor can walk anywhere", this);
            }

            if (TimeManager.Instance == null)
            {
                Debug.LogWarning("[LaborManager] no TimeManager, labor walks on real seconds instead of game minutes", this);
            }

            IsStarted = true;
        }

        // Walk every unit here instead
        private void Update()
        {
            // Walk on game time so labor matches the clock, real seconds if there is no TimeManager
            // Log on start
            float deltaGameMinutes = TimeManager.Instance != null ? TimeManager.Instance.DeltaGameMinutes : Time.deltaTime;

            TrySubscribeToDay();

            // Run only first time
            if (!_startHomesAssigned)
            {
                _startHomesAssigned = true;
                if (_assignHomelessAtStart) AssignHomelessAtStart();
            }

            if (_dayPending)
            {
                _dayPending = false;
                CountUnhappyDays();
            }

            if (!GameInput.IsBlocked && Keyboard.current != null && Keyboard.current[Keybinds.ToggleNightShift].wasPressedThisFrame)
                SetNightShift(!_nightShift);

            for (int i = 0; i < _units.Count; i++)
            {
                _units[i].Movement.UpdatePosition(deltaGameMinutes);
            }

            _jobs.UpdateJobs(deltaGameMinutes);
            _schedule.Update(deltaGameMinutes, _units, _jobs);
        }

        private void OnDestroy()
        {
            if (_subscribedToDay && TimeManager.Instance != null) TimeManager.Instance.OnDayChanged -= OnNewDay;
            _subscribedToDay = false;

            if (_instance == this)
            {
                _instance = null;
            }
        }

        // Debug only: path from the labor whose popup is open to the cell under the mouse, red cross when there is none
        private void OnDrawGizmos()
        {
            if (!_drawPathPreview || !Application.isPlaying || _grid == null || _pathfinder == null) return;

            LaborUnit selected = GetOpenPopupUnit();
            if (selected == null || !selected.Movement.HasCell) return;
            if (Mouse.current == null || Camera.main == null) return;

            // Same as GridInteractionController.GetMouseCell: the grid reads world z as height
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            mouseWorld.z = 0f;

            Vector2Int start = selected.Movement.Cell;
            Vector2Int goal = _grid.WorldToCell(mouseWorld);

            if (!_pathfinder.TryFindPath(start, goal, _previewPath))
            {
                Gizmos.color = Color.red;
                Vector3 center = _grid.CellToWorld(goal);
                Vector3 size = _grid.CellSize * 0.25f;
                Gizmos.DrawLine(center - size, center + size);
                Gizmos.DrawLine(center + new Vector3(-size.x, size.y), center + new Vector3(size.x, -size.y));
                return;
            }

            Gizmos.color = Color.green;
            Vector3 previous = _grid.CellToWorld(start);

            for (int i = 0; i < _previewPath.Count; i++)
            {
                Vector3 point = _grid.CellToWorld(_previewPath[i]);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }

        public void Register(LaborUnit unit)
        {
            if (unit == null || _units.Contains(unit))
            {
                return;
            }

            _units.Add(unit);
        }

        public void Unregister(LaborUnit unit)
        {
            if (unit == null)
            {
                return;
            }

            _units.Remove(unit);
            _jobs?.OnWorkerRemoved(unit);
        }

        public void AssignJob(LaborUnit unit, JobType job)
        {
            if (unit == null)
            {
                return;
            }

            unit.SetAssignedJob(job);
        }

        public void ClearJob(LaborUnit unit)
        {
            if (unit == null)
            {
                return;
            }

            unit.ClearAssignedJob();
        }

        // Searches the whole labor pool for the best fit for this job.
        public LaborUnit FindBestWorker(JobType job)
        {
            LaborUnit best = null;
            int bestStat = 0;

            for (int i = 0; i < _units.Count; i++)
            {
                if (!_units[i].IsLabor) continue;

                int stat = _units[i].GetStat(job);

                if (stat > bestStat)
                {
                    best = _units[i];
                    bestStat = stat;
                }
            }

            return best;
        }

        public static float GetMultiplier(LaborUnit unit, JobType job)
            => unit == null ? 0f : unit.GetStat(job) / k_ProficiencyBaseline;

        // Normal before Overworked, best stat first in each
        public void GetIdleWorkers(JobType job, List<LaborUnit> result)
        {
            result.Clear();

            for (int i = 0; i < _units.Count; i++)
            {
                LaborUnit unit = _units[i];
                if (unit.IsLabor && unit.IsIdle && unit.CanWork && unit.GetStat(job) > 0) result.Add(unit);
            }

            result.Sort((a, b) =>
            {
                int byZone = a.EnergyZone.CompareTo(b.EnergyZone);
                return byZone != 0 ? byZone : b.GetStat(job).CompareTo(a.GetStat(job));
            });
        }

        public LaborUnit FindBestAvailableWorker(JobType job)
        {
            GetIdleWorkers(job, _availableBuffer);
            return _availableBuffer.Count > 0 ? _availableBuffer[0] : null;
        }

        // 1 = full speed
        public float GetHappinessMultiplier(LaborUnit unit)
        {
            if (unit == null || _happinessSpeedCurve == null || _happinessSpeedCurve.length == 0) return 1f;
            return Mathf.Max(k_MinHappinessSpeed, _happinessSpeedCurve.Evaluate(unit.Happiness));
        }

        // Added to job status lines
        public static string GetSlowedText(LaborUnit unit)
        {
            if (unit == null || Instance == null) return null;
            return Instance.GetHappinessMultiplier(unit) < k_FullSpeedThreshold ? " (slowed: unhappy)" : null;
        }

        public int GetLaborCount()
        {
            int laborCount = 0;
            foreach (LaborUnit labor in _units)
            {
                if (!labor.IsLabor) continue;
                laborCount++;
            }
            return laborCount;
        }

        public float GetAverageLaborHappiness()
        {
            // Colony labor only, wild animals have no happiness in play
            float sumHappiness = 0;
            int laborCount = 0;
            foreach(LaborUnit labor in _units)
            {
                if (!labor.IsLabor) continue;

                sumHappiness += labor.Happiness;
                laborCount++;
            }

            return laborCount > 0 ? sumHappiness / laborCount : 0;
        }

        // For the HUD bar.
        public float GetAverageColonyEnergy()
        {
            float sum = 0f;
            int laborCount = 0;

            // Wild animals have no energy
            for (int i = 0; i < _units.Count; i++)
            {
                LaborUnit unit = _units[i];
                if (!unit.IsLabor) continue;

                laborCount++;
                sum += unit.EnergyFraction;
            }

            return laborCount > 0 ? sum / laborCount : 0f;
        }

        public void SetNightShift(bool on)
        {
            _nightShift = on;
            Debug.Log($"[LaborManager] Night shift {(on ? "ON" : "OFF")}");
        }

        internal void RaiseLaborLeft(LaborUnit unit, LaborLeaveReason reason) => OnLaborLeft?.Invoke(unit, reason);

        private void AssignHomelessAtStart()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                LaborUnit unit = _units[i];
                if (unit == null || !unit.IsLabor || unit.HasHome) continue;

                HouseStructure house = LaborRecruitment.FindHouseWithRoom(unit.Species);
                if (house == null) continue;

                house.AddOccupant(unit);
                Debug.Log($"[LaborManager] {unit.DisplayName} starts in {house.name}", unit);
            }
        }

        // TimeManager may start after us
        private void TrySubscribeToDay()
        {
            if (_subscribedToDay || TimeManager.Instance == null) return;

            TimeManager.Instance.OnDayChanged += OnNewDay;
            _subscribedToDay = true;
        }

        private void OnNewDay() => _dayPending = true;

        // Unhappy for too many days: turns wild
        private void CountUnhappyDays()
        {
            for (int i = _units.Count - 1; i >= 0; i--)
                _units[i].CountUnhappyDay(_unhappyDaysBeforeLeaving);
        }

        private static LaborUnit GetOpenPopupUnit()
        {
            PopupManager popups = PopupManager.Instance;
            if (popups == null || popups.State != PopupState.Popup) return null;

            LaborPopupTarget target = popups.Target as LaborPopupTarget;
            return target != null ? target.Unit : null;
        }
    }
}
