using System.Collections.Generic;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using Hydrosphere.Weather;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Controller
{
    /*  This Mode is for inspect information of certain type of object and cells
     *  Press I to toggle - independent of GameModeManager, since this is a read-only
     *  overlay (no clicks consumed), so it can stay on in parallel with Build/GridTest/None :
     *  Water cell will show waterAmount
     *  Normal cell e.g. dirt, will show water and capacity, but we'll leave it for now.
     *  After Implmenting Weather Controller or Manager, this will also show the temperature, water in air etc.
    */
    public class InspectController : GridInteractionController
    {
        private bool _isActive = false;
        private bool _showAll = false;

        // Reusable hashset, used in showall mode.
        private readonly HashSet<Vector3Int> _showAllPositionsBuffer = new HashSet<Vector3Int>();

        public static InspectController Instance { get; private set; }
        public static bool IsActive { get; private set; }

        // auto-creates itself on scene load, same pattern as GameModeManager/PlacementController
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (Instance == null)
                new GameObject("InspectController").AddComponent<InspectController>();
        }

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            IsActive = _isActive;
        }

        private void SetActive(bool active)
        {
            _isActive = active;
            IsActive = active;
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            // I toggles the overlay.
            if (Keyboard.current[Keybinds.ToggleInspectMode].wasPressedThisFrame)
            {
                SetActive(!_isActive);

                if (!_isActive)
                {
                    if (GameModeManager.Instance)
                        Time.timeScale = GameModeManager.Instance.IsAnyModeActive ? 1f : 0f;
                }

            }

            if (!_isActive) return;

            // A toggle between show every cell and single cell.
            if (Keyboard.current[Keybinds.ToggleShowAllCells].wasPressedThisFrame)
            {
                _showAll = !_showAll;
            }

            // Space toggle timescale 1 and 0
            if (Keyboard.current[Keybinds.ToggleTimeScale].wasPressedThisFrame)
            {
                Time.timeScale = Mathf.Approximately(Time.timeScale, 0f) ? 1f : 0f;
            }

        }

        private float GetCellQuickInfo( Vector3Int position )
        {
            /* This method will get the interest data according to cell type.
             * We have to seperate waterCell from terrainType since it label as NONE.
             */
            WaterCell waterCell = WaterManager.Instance.GetWaterCell(position);
            if (waterCell != null) return waterCell.GetWaterAmount();

            float ret = -1f;
            if (!_gridManager.TryGetCell(position, out GridCell cell)) return ret;

            // Wait for cells properties.
            switch (cell.Terrain)
            {
                case TerrainType.Clay:
                    break;
                case TerrainType.Loam:
                    break;
                case TerrainType.Sandy:
                    break;
                case TerrainType.Concrete:
                    break;
            }
            return ret;
        }

        private void OnGUI()
        {
            if (!_isActive || _gridManager == null || _camera == null || WaterManager.Instance == null) return;

            if (_showAll)
            {
                // Clear old set.
                _showAllPositionsBuffer.Clear();
                // Combine every cells, keep it in HashSet which we use for iteraion later.
                foreach (WaterCell waterCell in WaterManager.Instance.AllWaterCells)
                    _showAllPositionsBuffer.Add(waterCell.GetPosition());
                foreach (GridCell gridCell in _gridManager.GetAllCells())
                    _showAllPositionsBuffer.Add(gridCell.Position);

                foreach (Vector3Int position in _showAllPositionsBuffer)
                {
                    float quickData = GetCellQuickInfo(position);
                    if (quickData >= 0)
                        DrawCellLabel(new Vector2Int(position.x, position.y), $"{quickData:0.00}");
                }
            }

            if (Mouse.current != null)
            {
                Vector2Int hoveredCell = GetMouseCell();
                float quickData = GetCellQuickInfo((Vector3Int)hoveredCell);

                if (quickData >= 0)
                    DrawCellLabel(hoveredCell, $"{quickData:0.00}");
            }

            // Render this last.
            DrawWeatherPanel();
        }

        // Weather data.
        private void DrawWeatherPanel()
        {
            if (WeatherManager.Instance == null) return;

            WeatherManager weather = WeatherManager.Instance;

            float relativeHumidityPercent = weather.MaxAirCapacity > 0f
                ? Mathf.Clamp01(weather.AirMoisture / weather.MaxAirCapacity) * 100f
                : 0f;

            float waterInCells = weather.CalculateTotalCellWaterVolume();
            float totalWaterInSystem = waterInCells + weather.AirMoisture;

            const float width = 260f;
            const float height = 160f;
            Rect panelRect = new Rect(10f, 10f, width, height);

            GUI.Box(panelRect, "");
            GUILayout.BeginArea(panelRect);
            GUILayout.Label("  <b>Weather</b>");
            GUILayout.Label($"  Temperature: {weather.Temperature:0.0} C");
            GUILayout.Label($"  Air Moisture: {weather.AirMoisture:0.00} m3 ({relativeHumidityPercent:0.0}% RH)");
            GUILayout.Label($"  Last tick evaporated: {weather.LastEvaporationDepthMeters * 1000f:0.00} mm depth");
            GUILayout.Label($"  Water still in cells: {waterInCells:0.00} m3");
            GUILayout.Label($"  Total water (should stay constant): {totalWaterInSystem:0.00} m3");
            GUILayout.EndArea();
        }

        private static GUIStyle _centeredLabelStyle;

        private void DrawCellLabel(Vector2Int cell, string text)
        {
            const float width = 60f;
            const float height = 20f;

            Vector3 worldPosition = _gridManager.CellToWorld(cell);
            Vector3 screenPosition = _camera.WorldToScreenPoint(worldPosition);

            Rect rect = new Rect(
                screenPosition.x - width / 2f,
                Screen.height - screenPosition.y - height / 2f, width, height
                );

            if (_centeredLabelStyle == null)
            {
                _centeredLabelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            }

            GUI.Label(rect, text, _centeredLabelStyle);
        }
    }
}
