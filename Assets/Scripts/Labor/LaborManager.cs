using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.Calendar;
using System.Collections.Generic;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Labor
{
    public class LaborManager : MonoBehaviour
    {
        // Drag GridManager here
        [SerializeField] private GridManager _grid;

        private static LaborManager _instance;

        // Every unit alive
        private readonly List<LaborUnit> _units = new List<LaborUnit>();

        // For other to read
        public static LaborManager Instance => _instance;

        public int Count => _units.Count;

        public IReadOnlyList<LaborUnit> AllUnits => _units;

        private void Start()
        {
            if (_grid == null)
            {
                _grid = FindFirstObjectByType<GridManager>();

                if (_grid != null)
                {
                    Debug.LogWarning("[LaborManager] grid not linked, found one in the scene", this);
                }
            }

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
                _units[i].UpdatePosition(deltaGameMinutes);
            }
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

        // Code temporal remove in future
        public bool IsOnMap(Vector2 position)
        {
            if (_grid == null)
            {
                return true;
            }

            return _grid.TryGetStandingCell(position, out Vector2Int cell) && IsCellWalkable(cell);
        }

        // A labor's position is only a point on screen, and the same point can be the top of a tall column
        // or the ground behind it. So each labor keeps the column it stands on, and uses the methods below
        // to find it once and then follow it from step to step.

        // The column a labor at position stands on, and where it should stand.
        // A position over the side of a column is moved onto the top of that column. False without a grid.
        public bool TryPlaceOnGround(Vector2 position, out Vector2Int cell, out Vector2 standPosition)
        {
            cell = default;
            standPosition = position;
            if (_grid == null) return false;

            if (_grid.TryGetStandingCell(position, out cell)) return true;

            cell = _grid.WorldToCell(position);
            standPosition = _grid.CellToWorld(cell);
            return true;
        }

        // The column under position for a labor walking on ground of the given height.
        public Vector2Int GetCellAt(Vector2 position, int groundHeight) => _grid.WorldToCellAtHeight(position, groundHeight);

        public ColumnHeights GetColumnHeights(Vector2Int cell) => _grid.GetColumnHeights(cell);

        public Vector2 GetCellCenter(Vector2Int cell) => _grid.CellToWorld(cell);

        // A labor can step into a walkable cell on the same level. It doesn't climb up or drop down a ledge.
        public bool CanStepInto(Vector2Int cell, int groundHeight)
            => IsCellWalkable(cell) && _grid.GetGroundHeight(cell) == groundHeight;

        // The nearest walkable cell around start, searching outward one ring at a time
        // until the rings cover the whole map. False when the whole map is under water.
        public bool TryFindNearestDryCell(Vector2Int start, out Vector2Int dryCell)
        {
            dryCell = start;
            if (_grid == null) return false;

            // Far enough to reach every corner of the map from anywhere on it
            int maxRadius = Mathf.Max(_grid.MapArea.width, _grid.MapArea.height);

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        // Only the cells on this ring; the inner ones were checked already
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius) continue;

                        var cell = new Vector2Int(start.x + dx, start.y + dy);
                        if (!IsCellWalkable(cell)) continue;

                        dryCell = cell;
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IsCellWalkable(Vector2Int cell)
        {
            if (_grid == null)
            {
                return true;
            }

            // Inside the map, on ground, not under water and no structure on it
            return _grid.CanPlace(cell, Vector2Int.one, false);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
 
            _instance = this;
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