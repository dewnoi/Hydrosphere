using Hydrosphere.Calendar;
using Hydrosphere.Utility;
using Hydrosphere.Water;
using Hydrosphere.Weather;
using Hydrosphere.Weather.Rain;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Controller
{
    /*  This Mode is for inspect information of certain type of object and cells
     *  Press I to toggle - independent of GameModeManager, since this is a read-only
     *  overlay (no clicks consumed), so it can stay on in parallel with Build/GridTest/None :
     *  Water cell will show waterAmount
     *  Normal cell e.g. dirt, will show water and capacity, but we'll leave it for now.
     *  After Implementing Weather Controller or Manager, this will also show the temperature, water in air etc.
    */
    public class InspectController : GridInteractionController
    {
        private bool _isActive = false;
        private bool _showAll = false;

        // Reusable hashset, used in showall mode.
        private readonly HashSet<Vector3Int> _showAllPositionsBuffer = new HashSet<Vector3Int>();

        // Status panels shown in the bottom-left. add a new system in Awake by adding one line.
        private readonly List<IInspectPanel> _panels = new List<IInspectPanel>();

        // Infiltration debug.
        private readonly InfiltrationInspectDebug _infiltrationDebug = new InfiltrationInspectDebug();

        public static InspectController Instance { get; private set; }
        public static bool IsActive { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            IsActive = _isActive;

            // Order matter.
            _panels.Add(new WeatherInspectPanel());
            _panels.Add(new RainInspectPanel());
            _panels.Add(new WaterBalanceInspectPanel());
        }

        private void SetActive(bool active)
        {
            _isActive = active;
            IsActive = active;
        }

        private void Update()
        {
            if (GameInput.IsBlocked) return;
            if (Keyboard.current == null) return;

            // I toggles the overlay.
            if (Keyboard.current[Keybinds.ToggleInspectMode].wasPressedThisFrame)
            {
                SetActive(!_isActive);

                // Closing inspect hands time back to the player and stop infiltration debug.
                if (!_isActive)
                {
                    ReleaseTimeOverride();
                    _infiltrationDebug.Stop();
                }
            }

            if (!_isActive) return;

            // A toggle between show every cell and single cell.
            if (Keyboard.current[Keybinds.ToggleShowAllCells].wasPressedThisFrame)
            {
                _showAll = !_showAll;
            }

            // Infiltration column picking: O checks infiltrationa at column, P adds moisture to it, K reduce water to it. Press again to turn off.
            if (Keyboard.current[Keybinds.ToggleCheckInfiltrationMode].wasPressedThisFrame)
            {
                _infiltrationDebug.Toggle(InfiltrationInspectDebug.Mode.Check);
            }
            if (Keyboard.current[Keybinds.ToggleAddMoistureMode].wasPressedThisFrame)
            {
                _infiltrationDebug.Toggle(InfiltrationInspectDebug.Mode.AddMoisture);
            }
            if (Keyboard.current[Keybinds.ToggleReduceWaterMode].wasPressedThisFrame)
            {
                _infiltrationDebug.Toggle(InfiltrationInspectDebug.Mode.ReduceWater);
            }

            // Space flips time whatever else is pausing it.
            if (Keyboard.current[Keybinds.ToggleTimeScale].wasPressedThisFrame)
            {
                ToggleTimeOverride();
            }

        }

        private void ToggleTimeOverride()
        {
            TimeManager time = TimeManager.Instance;
            if (time == null) return;

            if (time.IsPaused)
            {
                // Drop our own pause first and force run pauses.
                time.ReleasePause(this);
                if (time.IsPaused) time.RequestForceRun(this);
            }
            else
            {
                // Drop our own force run and pause normal.
                time.ReleaseForceRun(this);
                if (!time.IsPaused) time.RequestPause(this);
            }
        }

        private void ReleaseTimeOverride()
        {
            if (TimeManager.Instance == null) return;

            TimeManager.Instance.ReleasePause(this);
            TimeManager.Instance.ReleaseForceRun(this);
        }

        private float GetCellQuickInfo( Vector3Int position )
        {
            /* This method will get the interest data according to cell type.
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

        private float GetCellSecondInfo(Vector3Int position)
        {
            WaterCell waterCell = WaterManager.Instance.GetWaterCell(position);
            if (waterCell != null) return waterCell.GetQuality();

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
            if (GameInput.IsBlocked) return;
            if (!_isActive || _gridManager == null || _camera == null || WaterManager.Instance == null) return;

            Vector2Int hoveredCell = GetMouseCell();

            if (_showAll)
            {
                // Water cells are in GridManager's cells too, so one loop covers ground and water.
                foreach (GridCell gridCell in _gridManager.GetAllCells())
                {
                    Vector3Int position = gridCell.Position;
                    float quickData = GetCellQuickInfo(position);
                    if (new Vector2Int(position.x, position.y) == hoveredCell) quickData = GetCellSecondInfo(position);
                    if (quickData >= 0)
                        DrawCellLabel(new Vector2Int(position.x, position.y), $"{quickData:0.00}");
                }
            }

            if (Mouse.current != null && !_showAll)
            {
                float quickData = GetCellQuickInfo((Vector3Int)hoveredCell);

                if (quickData >= 0)
                    DrawCellLabel(hoveredCell, $"{quickData:0.00}");
            }

            // Render this last.
            DrawInfoPanels();
        }

        private void DrawInfoPanels()
        {
            const float offsetX = 10f;
            const float offsetBottom = 10f;
            const float panelWidth = 260f;
            const float panelPadding = 6f;
            const float panelBorderGap = 10f;
            float lastY = Screen.height - offsetBottom;

            // Read device actually renders a instead of using constants.
            float lineHeight = GUI.skin.label.lineHeight;
            // some skin top != bottom
            float lineGap = Mathf.Max(GUI.skin.label.margin.top, GUI.skin.label.margin.bottom);

            foreach (IInspectPanel panel in _panels)
            {
                if (!panel.IsAvailable) continue;

                // (Line x lineHeight) + ( Line x (2 x lineGap) ) + panelBorderGap.
                // lineGap is x2 since it have to add to top and bottom.
                float height = panel.LineCount * GUI.skin.label.lineHeight + panel.LineCount * 2 * lineGap + panelBorderGap;
                lastY -= height;
                panel.Draw(new Rect(offsetX, lastY, panelWidth, height));
                lastY -= panelPadding;
            }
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