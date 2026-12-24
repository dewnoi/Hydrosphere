using System;
using System.Collections.Generic;
using Hydrosphere.Controller;
using Hydrosphere.GridSystem;
using Hydrosphere.Structures;
using UnityEngine;

namespace Hydrosphere.Labor
{
    public class HousePicker
    {
        private const string k_MarkerName = "HousePickMarker_";
        private const float k_MarkerWidth = 0.03f;
        private static readonly Color k_MarkerColor = new Color(0.3f, 1f, 0.4f, 1f);

        private readonly List<HouseStructure> _houses = new List<HouseStructure>();
        private readonly List<Vector3Int> _candidates = new List<Vector3Int>();
        private readonly List<GridCursor> _markers = new List<GridCursor>();
        private Action<HouseStructure> _onPicked;
        private bool _isPicking;

        public bool IsPicking => _isPicking;

        public bool Begin(IReadOnlyList<HouseStructure> houses, Action<HouseStructure> onPicked)
        {
            TilePickerController picker = TilePickerController.Instance;
            if (picker == null || picker.IsPicking || houses == null || houses.Count == 0) return false;

            GridManager grid = GridManager.Instance;
            if (grid == null) return false;

            _houses.Clear();
            _houses.AddRange(houses);
            _onPicked = onPicked;

            _candidates.Clear();
            foreach (HouseStructure house in _houses)
                for (int x = 0; x < house.Size.x; x++)
                    for (int y = 0; y < house.Size.y; y++)
                    {
                        var column = new Vector2Int(house.GridPosition.x + x, house.GridPosition.y + y);
                        _candidates.Add(new Vector3Int(column.x, column.y, grid.GetTopHeight(column)));
                    }

            ShowMarkers();
            _isPicking = true;

            // Picker closes the popup while it runs
            picker.BeginPick(_candidates, OnCellPicked);
            return true;
        }

        // Picker ends by a pick or by cancel
        public void Tick()
        {
            if (_isPicking && (TilePickerController.Instance == null || !TilePickerController.Instance.IsPicking))
                End();
        }

        public void End()
        {
            _isPicking = false;
            _onPicked = null;

            foreach (GridCursor marker in _markers) marker.Destroy();
            _markers.Clear();
        }

        private void OnCellPicked(Vector3Int cell)
        {
            HouseStructure house = FindHouseAt(new Vector2Int(cell.x, cell.y));
            Action<HouseStructure> onPicked = _onPicked;
            End();

            if (house != null) onPicked?.Invoke(house);
        }

        private HouseStructure FindHouseAt(Vector2Int cell)
        {
            foreach (HouseStructure house in _houses)
            {
                if (house == null) continue;
                if (new RectInt(house.GridPosition, house.Size).Contains(cell)) return house;
            }

            return null;
        }

        private void ShowMarkers()
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) return;

            foreach (Vector3Int cell in _candidates)
            {
                var column = new Vector2Int(cell.x, cell.y);
                var marker = new GridCursor(k_MarkerName + column, k_MarkerWidth);
                marker.Show(grid.CellToWorld(column), grid.CellSize, k_MarkerColor);
                marker.SetVisible(true);
                _markers.Add(marker);
            }
        }
    }
}
