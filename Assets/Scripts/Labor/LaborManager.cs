using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Calendar;
using System.Collections.Generic;
using Hydrosphere.GridSystem;
using UnityEngine.InputSystem;

namespace Hydrosphere.Labor
{
    public class LaborManager : MonoBehaviour
    {
        public const float k_DefaultOverworkThresholdFraction = 0.3f;

        // Drag GridManager here
        [SerializeField] private GridManager _grid;

        [Header("Energy")]
        [Tooltip("Share of a labor's max energy (set per species in LaborDefinition). At or below it the labor is Overworked: it still works but loses happiness.")]
        [SerializeField] [Range(0f, 1f)] private float _overworkThresholdFraction = k_DefaultOverworkThresholdFraction;
        [Tooltip("Happiness points (0-100) lost per game hour of work while Overworked.")]
        [SerializeField] [Min(0f)] private float _overworkHappinessLossPerHour = 5f;

        [Header("Debug")]
        [Tooltip("Draw the path from the selected labor to the mouse. Turn Gizmos on in the Game view.")]
        [SerializeField] private bool _drawPathPreview = true;

        private readonly List<Vector2Int> _previewPath = new List<Vector2Int>();

        private static LaborManager _instance;

        // Every unit alive
        private readonly List<LaborUnit> _units = new List<LaborUnit>();

        // For other to read
        public static LaborManager Instance => _instance;

        public int Count => _units.Count;

        public float OverworkThresholdFraction => _overworkThresholdFraction;

        public float OverworkHappinessLossPerHour => _overworkHappinessLossPerHour;

        public IReadOnlyList<LaborUnit> AllUnits => _units;

        // Walk rules and path search, shared by every labor
        public LaborNavigation Navigation => _navigation;

        public LaborPathfinder Pathfinder => _pathfinder;

        // Jobs waiting for or being done by labor
        public LaborJobQueue Jobs => _jobs;

        private LaborNavigation _navigation;
        private LaborPathfinder _pathfinder;
        private LaborJobQueue _jobs;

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
        }

        // Walk every unit here instead 
        private void Update()
        {
            // Walk on game time so labor matches the clock, real seconds if there is no TimeManager
            // Log on start
            float deltaGameMinutes = TimeManager.Instance != null ? TimeManager.Instance.DeltaGameMinutes : Time.deltaTime;

            for (int i = 0; i < _units.Count; i++)
            {
                _units[i].Movement.UpdatePosition(deltaGameMinutes);
            }

            _jobs.UpdateJobs(deltaGameMinutes);
        }

        // as for now i set 2 as baseline ( 0 cant, 1 bad, 2 avg, 3 good, 4 very good, 5 best)
        private const float k_ProficiencyBaseline = 2f;

        // Searches the whole labor pool for the best fit for this job.
        public LaborUnit FindBestWorker(JobType job)
        {
            LaborUnit best = null;
            int bestStat = 0;

            for (int i = 0; i < _units.Count; i++)
            {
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
                if (unit.IsIdle && unit.CanWork && unit.GetStat(job) > 0) result.Add(unit);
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

        private readonly List<LaborUnit> _availableBuffer = new List<LaborUnit>();

        // For the HUD bar.
        public void GetColonyEnergy(out float average, out int overworked, out int exhausted)
        {
            average = 0f;
            overworked = 0;
            exhausted = 0;

            if (_units.Count == 0) return;

            float sum = 0f;

            for (int i = 0; i < _units.Count; i++)
            {
                LaborUnit unit = _units[i];
                sum += unit.EnergyFraction;

                if (unit.EnergyZone == LaborEnergyZone.Overworked) overworked++;
                else if (unit.EnergyZone == LaborEnergyZone.Exhausted) exhausted++;
            }

            average = sum / _units.Count;
        }

        // this get the multiplier, stats/baseline(2)
  
        public float GetProficiencyMultiplier(JobType job)
        {
            LaborUnit worker = FindBestWorker(job);
            return worker == null ? 0f : worker.GetStat(job) / k_ProficiencyBaseline;
        }

        public int CountOnJob(JobType job)
        {
            int count = 0;
 
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].AssignedJob == job)
                {
                    count++;
                }
            }
 
            return count;
        }

        public int CountBySpecies(LaborSpecies species)
        {
            int count = 0;
 
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].Species == species)
                {
                    count++;
                }
            }
 
            return count;
        }

        public int CountIdle()
        {
            int count = 0;
 
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].IsIdle)
                {
                    count++;
                }
            }
 
            return count;
        }

        public LaborUnit FindHomelessLabor(LaborSpecies? preferredSpecies = null)
        {
            LaborUnit fallback = null;

            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].HasHome) continue;

                if (preferredSpecies == null || _units[i].Species == preferredSpecies)
                    return _units[i];

                if (fallback == null) fallback = _units[i];
            }

            return fallback;
        }

        // Null when everyone is busy
        public LaborUnit FindIdleLabor()
        {
            for (int i = 0; i < _units.Count; i++)
            {
                if (_units[i].IsIdle)
                {
                    return _units[i];
                }
            }

            return null;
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
        }
 
        // Debug only: path from the selected labor to the cell under the mouse, red cross when there is none
        private void OnDrawGizmos()
        {
            if (!_drawPathPreview || !Application.isPlaying || _grid == null || _pathfinder == null) return;

            LaborUnit selected = LaborSelection.Selected;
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

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }

}