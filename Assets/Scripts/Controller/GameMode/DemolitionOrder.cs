using System.Collections.Generic;
using Hydrosphere.GridSystem;
using Hydrosphere.Labor;
using Hydrosphere.Structures;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Controller
{
    public class DemolitionOrder : MonoBehaviour, IPopupStatusSource
    {
        private const string k_MarkerName = "DemolishMarker_";

        private PlayerStructure _structure;
        private SpriteRenderer _renderer;
        private Color _originalColor;
        private float _refundRatio;
        private LaborJob _job;
        private readonly List<GridCursor> _markers = new List<GridCursor>();

        public static DemolitionOrder Begin(PlayerStructure structure, float timeRatio, float energyRatio, float refundRatio,
            Color tint, Color outlineColor, float outlineWidth)
        {
            DemolitionOrder order = structure.gameObject.AddComponent<DemolitionOrder>();
            order.Setup(structure, timeRatio, energyRatio, refundRatio, tint, outlineColor, outlineWidth);
            return order;
        }

        // New Text add to Tooltip
        public void AddStatusLines(TextBlockViewModel viewModel)
        {
            viewModel.AddLine("Marked for demolition");
            viewModel.AddMinorLine(GetJobStatusText());
        }

        public void Cancel()
        {
            if (_job != null) LaborManager.Instance?.Jobs?.Cancel(_job);
            else EndOrder();
        }

        private void Setup(PlayerStructure structure, float timeRatio, float energyRatio, float refundRatio,
            Color tint, Color outlineColor, float outlineWidth)
        {
            _structure = structure;
            _refundRatio = refundRatio;

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _originalColor = _renderer.color;
                _renderer.color = _originalColor * tint;
            }

            ShowOutline(outlineColor, outlineWidth);

            var buildData = structure.Data as BuildableStructureData;
            float workMinutes = buildData != null ? buildData.BuildWorkMinutes * timeRatio : 0f;
            float energyCost = buildData != null ? buildData.BuildEnergyCost * energyRatio : 0f;

            _job = new LaborJob(JobType.Build, new RectInt(structure.GridPosition, structure.Size), workMinutes, energyCost)
            {
                IsValid = () => this != null,
                OnCompleted = (job, multiplier) => Complete(),
                OnCancelled = _ =>
                {
                    _job = null;
                    EndOrder();
                }
            };

            LaborManager.Instance.Jobs.Enqueue(_job);
        }

        // One outline per footprint cell
        private void ShowOutline(Color color, float width)
        {
            GridManager grid = GridManager.Instance;

            for (int x = 0; x < _structure.Size.x; x++)
                for (int y = 0; y < _structure.Size.y; y++)
                {
                    var cell = new Vector2Int(_structure.GridPosition.x + x, _structure.GridPosition.y + y);
                    var marker = new GridCursor(k_MarkerName + cell, width);
                    marker.Show(grid.CellToWorld(cell), grid.CellSize, color);
                    marker.SetVisible(true);
                    _markers.Add(marker);
                }
        }

        private void Complete()
        {
            _job = null;
            ClearOutline();

            PlacementController.RefundCost(_structure.Data, _refundRatio);
            Debug.Log($"[DemolitionOrder] Demolished {_structure.Data.StructureName} at {_structure.GridPosition}");

            // Destroys the building and this component with it
            GridManager.Instance.Remove(_structure.GridPosition, _structure.Size);
        }

        // Cancelled, revert back
        private void EndOrder()
        {
            ClearOutline();
            if (_renderer != null) _renderer.color = _originalColor;
            Destroy(this);
        }

        private string GetJobStatusText()
        {
            if (_job == null) return "Right-click to cancel";

            string workerName = _job.Worker != null ? _job.Worker.DisplayName : null;
            string progress = $"{_job.Progress * 100f:0}%";

            switch (_job.State)
            {
                case LaborJobState.Walking:
                    return $"Walking: {workerName} · {progress}";
                case LaborJobState.Working:
                    return $"Demolishing: {workerName} {progress}{LaborManager.GetSlowedText(_job.Worker)}";
                default:
                    string waiting = LaborManager.Instance?.WaitingForMorningText ?? "Waiting for a builder";
                    return _job.WorkDone > 0f ? $"{waiting} · {progress}" : waiting;
            }
        }

        private void ClearOutline()
        {
            foreach (GridCursor marker in _markers) marker.Destroy();
            _markers.Clear();
        }

        // Building removed some other way
        private void OnDestroy()
        {
            if (_job != null)
            {
                LaborJob job = _job;
                _job = null;
                LaborManager.Instance?.Jobs?.Cancel(job);
            }

            ClearOutline();
        }
    }
}
