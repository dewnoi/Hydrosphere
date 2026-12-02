using System.Collections.Generic;
using Hydrosphere.GridSystem;
using Hydrosphere.Structures;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Walks cell by cell along paths.
    [RequireComponent(typeof(LaborView))]
    public class LaborMovement : MonoBehaviour
    {
        private const float k_ArrivalDistance = 0.05f;

        // When the whole map is under water, wait this many game minutes before searching it again
        private const float k_DrySearchRetryMinutes = 10f;

        // A blocked MoveTo looks for a new path this often, in game minutes
        private const float k_RepathRetryMinutes = 2f;

        // Random cells tried per wander before resting
        private const int k_WanderTries = 6;

        // Movement runs on TimeManager's game minutes
        [Tooltip("World units per game minute.")]
        [SerializeField] private float _moveSpeed = 0.1f;
        [Tooltip("How far from its house (or spawn cell) it wanders, in cells.")]
        [SerializeField] private int _wanderRadius = 3;
        [Tooltip("Shortest rest between walks, in game minutes.")]
        [SerializeField] private float _minPauseTime = 90f;
        [Tooltip("Longest rest between walks, in game minutes.")]
        [SerializeField] private float _maxPauseTime = 150f;

        private LaborView _view;
        private LaborUnit _unit;

        // LaborView moves the sprite by the difference
        private Vector2 _visual;

        // The column this labor stands on and the height of its ground. The position alone can't tell
        // the ground from a taller column in front of it, so the labor follows its own column as it walks.
        private Vector2Int _cell;
        private int _groundHeight;
        private bool _hasCell; // False until the first update, and always without a grid

        // Where a homeless labor wanders around
        private Vector2Int _spawnCell;

        // _pathIndex is the cell it is walking into
        private readonly List<Vector2Int> _path = new List<Vector2Int>();
        private int _pathIndex;

        // find searching path here first, so a failed try leaves real path alone
        private readonly List<Vector2Int> _pathBuffer = new List<Vector2Int>();

        private float _pauseTimer;

        private bool _isSleeping;

        // MoveTo command
        private bool _hasCommand;
        private RectInt _commandArea;
        private bool _commandStopNextToGoal;
        private bool _arrived;
        private bool _isBlocked;
        private float _repathTimer;

        // True while walking out of water that flowed onto this labor's cell
        private bool _isEscapingWater;
        private float _drySearchCooldown;

        public Vector2Int Cell => _cell;

        public bool HasCell => _hasCell;

        public bool IsWalking => _pathIndex < _path.Count;

        public bool IsSleeping => _isSleeping;

        public bool IsEscapingWater => _isEscapingWater;

        public void SetSleeping(bool sleeping)
        {
            _isSleeping = sleeping;

            if (sleeping && !_isEscapingWater) ClearPath();
        }

        // MoveTo was called and Stop wasn't yet
        public bool HasCommand => _hasCommand;

        // Standing at the MoveTo goal
        public bool HasArrived => _hasCommand && _arrived;

        // MoveTo goal can't be reached right now, it keeps retrying
        public bool IsBlocked => _hasCommand && _isBlocked;

        // LaborUnit adds this before itself, so look it up when needed
        private LaborUnit Unit
        {
            get
            {
                if (_unit == null) _unit = GetComponent<LaborUnit>();
                return _unit;
            }
        }

        private LaborView View
        {
            get
            {
                if (_view == null) _view = GetComponent<LaborView>();
                return _view;
            }
        }

        private static LaborNavigation Navigation => LaborManager.Instance.Navigation;

        private static LaborPathfinder Pathfinder => LaborManager.Instance.Pathfinder;

        // Wander center: the house when it has one
        private Vector2Int Anchor
        {
            get
            {
                HouseStructure home = Unit != null ? Unit.AssignedHome : null;
                return home != null ? home.GridPosition : _spawnCell;
            }
        }

        // Walk to goal and stay there. stopNextToGoal for goals that can't be stood on
        // False when there is no path, and the labor is left as it was
        public bool MoveTo(Vector2Int goal, bool stopNextToGoal = false)
            => MoveToArea(new RectInt(goal, Vector2Int.one), stopNextToGoal);

        // Same, for an area such as a building footprint: any walkable cell touching it when stopNextToArea
        public bool MoveToArea(RectInt area, bool stopNextToArea)
        {
            if (!_hasCell || LaborManager.Instance == null) return false;

            if (!_isEscapingWater && !Pathfinder.TryFindPathToArea(_cell, area, _pathBuffer, stopNextToArea)) return false;

            _hasCommand = true;
            _commandArea = area;
            _commandStopNextToGoal = stopNextToArea;
            _arrived = false;
            _isBlocked = false;
            _pauseTimer = 0f;

            if (_isEscapingWater) return true;

            ClearPath();
            _path.AddRange(_pathBuffer);

            // Already at the goal
            if (_path.Count == 0) OnPathFinished();

            return true;
        }

        // Drop the command and go back to wandering
        public void Stop()
        {
            _hasCommand = false;
            _arrived = false;
            _isBlocked = false;

            if (!_isEscapingWater) ClearPath();

            _pauseTimer = Random.Range(_minPauseTime, _maxPauseTime);
        }

        public void UpdatePosition(float deltaTime)
        {
            if (!TryFollowCell(out ColumnHeights heights)) return;

            // Water can flow onto a labor's cell. It walks out first, since no path starts in water.
            if (_isEscapingWater || heights.IsFlooded)
            {
                EscapeWater(deltaTime);
                return;
            }

            if (_isSleeping) return;

            if (IsWalking)
            {
                WalkPath(deltaTime);
                return;
            }

            if (_hasCommand)
            {
                UpdateBlockedCommand(deltaTime);
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= deltaTime;
                return;
            }

            if (!TryStartWander())
            {
                _pauseTimer = Random.Range(_minPauseTime, _maxPauseTime);
            }
        }

        // Random reachable cell near the anchor
        private bool TryStartWander()
        {
            Vector2Int anchor = Anchor;

            for (int i = 0; i < k_WanderTries; i++)
            {
                var target = new Vector2Int(
                    anchor.x + Random.Range(-_wanderRadius, _wanderRadius + 1),
                    anchor.y + Random.Range(-_wanderRadius, _wanderRadius + 1));

                if (target == _cell || !Navigation.IsWalkable(target)) continue;

                if (TryStartPath(new RectInt(target, Vector2Int.one), false)) return true;
            }

            // Nothing reachable around the house (or it's far away): wander where it stands instead of freezing
            if (anchor == _cell) return false;

            for (int i = 0; i < k_WanderTries; i++)
            {
                var target = new Vector2Int(
                    _cell.x + Random.Range(-_wanderRadius, _wanderRadius + 1),
                    _cell.y + Random.Range(-_wanderRadius, _wanderRadius + 1));

                if (target == _cell || !Navigation.IsWalkable(target)) continue;

                if (TryStartPath(new RectInt(target, Vector2Int.one), false)) return true;
            }

            return false;
        }

        private bool TryStartPath(RectInt area, bool stopNextToArea)
        {
            ClearPath();

            if (!Pathfinder.TryFindPathToArea(_cell, area, _path, stopNextToArea))
            {
                _path.Clear();
                return false;
            }

            // Already at the goal
            if (_path.Count == 0) OnPathFinished();

            return true;
        }

        private void WalkPath(float deltaTime)
        {
            if (!IsWalking) return;

            Vector2Int next = _path[_pathIndex];

            if (!Navigation.CanStep(_cell, next, _isEscapingWater))
            {
                OnPathBroken();
                return;
            }

            Vector2 target = Navigation.GetStandPoint(next);
            Vector2 position = Vector2.MoveTowards(_visual, target, _moveSpeed * deltaTime);

            // Mid-step
            SetPosition(position, Navigation.FrontMost(_cell, next));

            if (!IsAt(target, position)) return;

            SetPosition(target, next);
            _cell = next;
            _groundHeight = Navigation.GetColumnHeights(_cell).Ground;
            _pathIndex++;

            if (IsWalking) return;

            if (_isEscapingWater) FinishEscape();
            else OnPathFinished();
        }

        private void OnPathFinished()
        {
            ClearPath();

            if (_hasCommand)
            {
                _arrived = true;
                return;
            }

            _pauseTimer = Random.Range(_minPauseTime, _maxPauseTime);
        }

        // Step ahead got blocked. A command finds a new way, wandering just rests
        private void OnPathBroken()
        {
            ClearPath();
            SnapToCell();

            // still in water, next frame searches a new way out
            if (_isEscapingWater)
            {
                _isEscapingWater = false;
                return;
            }

            if (!_hasCommand)
            {
                _pauseTimer = Random.Range(_minPauseTime, _maxPauseTime);
                return;
            }

            if (!TryStartPath(_commandArea, _commandStopNextToGoal))
            {
                _isBlocked = true;
                _repathTimer = k_RepathRetryMinutes;
            }
        }

        // Standing still under a command: arrived, or blocked and retrying
        private void UpdateBlockedCommand(float deltaTime)
        {
            if (!_isBlocked) return;

            _repathTimer -= deltaTime;
            if (_repathTimer > 0f) return;

            if (TryStartPath(_commandArea, _commandStopNextToGoal))
            {
                _isBlocked = false;
            }
            else
            {
                _repathTimer = k_RepathRetryMinutes;
            }
        }

        private void ClearPath()
        {
            _path.Clear();
            _pathIndex = 0;
        }

        // Back onto its own cell, when a step is cancelled halfway
        private void SnapToCell()
        {
            SetPosition(Navigation.GetStandPoint(_cell), _cell);
        }

        // Finds the column under the labor the first time. After that, keeps the labor on top of that
        // column when the ground there is dug or built up. Gives the column's heights; false without a grid.
        private bool TryFollowCell(out ColumnHeights heights)
        {
            heights = default;

            if (LaborManager.Instance == null || !Navigation.HasGrid) return false;

            if (!_hasCell)
            {
                if (!Navigation.TryPlaceOnGround(transform.position, out _cell))
                {
                    return false;
                }

                _hasCell = true;
                _spawnCell = _cell;
                _groundHeight = Navigation.GetColumnHeights(_cell).Ground;
                SetPosition(Navigation.GetStandPoint(_cell), _cell);
            }

            heights = Navigation.GetColumnHeights(_cell);

            if (heights.Ground != _groundHeight && !_isEscapingWater)
            {
                _groundHeight = heights.Ground;

                // Stand on the new top, and plan again from here if it was walking
                if (IsWalking) OnPathBroken();
                else SnapToCell();
            }

            return true;
        }

        // Walks out of water along a path to the nearest dry cell: cell by cell, 4 directions, ±1 block, like normal walking,
        // but wading through flooded cells. If no dry cell is in reach it waits, and only searches again after a cooldown.
        private void EscapeWater(float deltaTime)
        {
            if (!_isEscapingWater)
            {
                if (_drySearchCooldown > 0f)
                {
                    _drySearchCooldown -= deltaTime;
                    return;
                }

                ClearPath();

                if (!Pathfinder.TryFindPathToDryCell(_cell, _path))
                {
                    _path.Clear();
                    _drySearchCooldown = k_DrySearchRetryMinutes;
                    return;
                }

                _isEscapingWater = true;
                _pauseTimer = 0f;
            }

            if (!IsWalking)
            {
                _isEscapingWater = false;
                return;
            }

            WalkPath(deltaTime);
        }

        private void FinishEscape()
        {
            ClearPath();
            _isEscapingWater = false;

            if (!_hasCommand)
            {
                _pauseTimer = Random.Range(_minPauseTime, _maxPauseTime);
                return;
            }

            _arrived = false;

            if (!TryStartPath(_commandArea, _commandStopNextToGoal))
            {
                _isBlocked = true;
                _repathTimer = k_RepathRetryMinutes;
            }
        }

        private bool IsAt(Vector2 target, Vector2 position)
        {
            return Vector2.Distance(position, target) <= k_ArrivalDistance;
        }

        private void SetPosition(Vector2 visual, Vector2Int sortCell)
        {
            _visual = visual;

            Vector3 root = Navigation.GetStandPosition(sortCell);
            transform.position = root;
            View.SetVisualOffset(visual - (Vector2)root);
        }
    }
}
