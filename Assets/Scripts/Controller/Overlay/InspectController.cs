using Hydrosphere.Utility;
using Hydrosphere.Water;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Structures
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
            if (Keyboard.current.iKey.wasPressedThisFrame)
            {
                SetActive(!_isActive);
            }

            if (!_isActive) return;

            // A toggle between show every cell and single cell.
            if (Keyboard.current.aKey.wasPressedThisFrame)
            {
                _showAll = !_showAll;
            }

            // Space toggle timescale 1 and 0
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Time.timeScale = Mathf.Approximately(Time.timeScale, 0f) ? 1f : 0f;
            }

        }

        private void OnGUI()
        {
            if (!_isActive || _gridManager == null || Camera.main == null || WaterManager.Instance == null) return;

            if (_showAll)
            {
                // show water amount of all water cells exist.
                foreach (WaterCell waterCell in WaterManager.Instance.AllWaterCells)
                {
                    Vector3Int position = waterCell.GetPosition();
                    DrawCellLabel(new Vector2Int(position.x, position.y), $"{waterCell.GetWaterAmount():0.00}");
                }

                return;
            }

            if (Mouse.current == null) return;

            Vector2Int hoveredCell = GetMouseCell();
            WaterCell hoveredWaterCell = WaterManager.Instance.GetWaterCell(new Vector3Int(hoveredCell.x, hoveredCell.y, 0));
            if (hoveredWaterCell == null) return;

            DrawCellLabel(hoveredCell, $"{hoveredWaterCell.GetWaterAmount():0.00}");
        }

        private static GUIStyle _centeredLabelStyle;

        private void DrawCellLabel(Vector2Int cell, string text)
        {
            const float width = 60f;
            const float height = 20f;

            Vector3 worldPosition = _gridManager.CellToWorld(cell);
            Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);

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
