using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Labor
{
    public class LaborPathfinder
    {
        public const int k_DefaultSearchLimit = 4000;

        private readonly LaborNavigation _navigation;

        // Reused
        private readonly Dictionary<Vector2Int, Vector2Int> _cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        private readonly Dictionary<Vector2Int, int> _costSoFar = new Dictionary<Vector2Int, int>();
        private readonly HashSet<Vector2Int> _closed = new HashSet<Vector2Int>();
        private readonly MinHeap _open = new MinHeap();

        public LaborPathfinder(LaborNavigation navigation)
        {
            _navigation = navigation;
        }

        public bool TryFindPath(Vector2Int start, Vector2Int goal, List<Vector2Int> path,
            bool stopNextToGoal = false, int searchLimit = k_DefaultSearchLimit)
        {
            path.Clear();

            if (IsGoal(start, goal, stopNextToGoal)) return true;
            if (!stopNextToGoal && !_navigation.IsWalkable(goal)) return false;

            _cameFrom.Clear();
            _costSoFar.Clear();
            _closed.Clear();
            _open.Clear();

            _costSoFar[start] = 0;
            _open.Push(start, Heuristic(start, goal));

            int searched = 0;

            while (_open.Count > 0)
            {
                Vector2Int current = _open.Pop();

                // Same cell can be in the heap twice, only the cheapest one counts
                if (!_closed.Add(current)) continue;

                if (IsGoal(current, goal, stopNextToGoal))
                {
                    BuildPath(start, current, path);
                    return true;
                }

                if (++searched > searchLimit) return false;

                int nextCost = _costSoFar[current] + 1;

                foreach (Vector2Int direction in LaborNavigation.PlaneDirection)
                {
                    Vector2Int next = current + direction;

                    if (!_navigation.CanStep(current, next)) continue;
                    if (_costSoFar.TryGetValue(next, out int known) && known <= nextCost) continue;

                    _costSoFar[next] = nextCost;
                    _cameFrom[next] = current;
                    _open.Push(next, nextCost + Heuristic(next, goal));
                }
            }

            return false;
        }

        private static bool IsGoal(Vector2Int cell, Vector2Int goal, bool stopNextToGoal)
        {
            if (!stopNextToGoal) return cell == goal;

            return Heuristic(cell, goal) == 1;
        }

        // Manhattan distance
        private static int Heuristic(Vector2Int a, Vector2Int b)
            => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        // Walk back from the end then flip
        private void BuildPath(Vector2Int start, Vector2Int end, List<Vector2Int> path)
        {
            Vector2Int cell = end;

            while (cell != start)
            {
                path.Add(cell);
                cell = _cameFrom[cell];
            }

            path.Reverse();
        }

        private class MinHeap
        {
            private readonly List<(Vector2Int cell, int priority)> _items = new List<(Vector2Int, int)>();

            public int Count => _items.Count;

            public void Clear() => _items.Clear();

            public void Push(Vector2Int cell, int priority)
            {
                _items.Add((cell, priority));

                int child = _items.Count - 1;

                while (child > 0)
                {
                    int parent = (child - 1) / 2;
                    if (_items[parent].priority <= _items[child].priority) break;

                    (_items[parent], _items[child]) = (_items[child], _items[parent]);
                    child = parent;
                }
            }

            public Vector2Int Pop()
            {
                Vector2Int top = _items[0].cell;
                int last = _items.Count - 1;

                _items[0] = _items[last];
                _items.RemoveAt(last);

                int parent = 0;

                while (true)
                {
                    int left = parent * 2 + 1;
                    int right = left + 1;
                    int smallest = parent;

                    if (left < _items.Count && _items[left].priority < _items[smallest].priority) smallest = left;
                    if (right < _items.Count && _items[right].priority < _items[smallest].priority) smallest = right;
                    if (smallest == parent) break;

                    (_items[parent], _items[smallest]) = (_items[smallest], _items[parent]);
                    parent = smallest;
                }

                return top;
            }
        }
    }
}
