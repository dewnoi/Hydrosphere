using Hydrosphere.GridSystem;
using Hydrosphere.Labor;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Structures
{
    // Can be any buildable structure site
    public class ConstructionSite : PlayerStructure, IPopupTarget
    {
        private const float k_SiteAlpha = 0.45f;

        private PlaceableOption _option;
        private LaborJob _job;

        private BuildableStructureData BuildData => _data as BuildableStructureData;

        public Vector3 AnchorWorldPosition => transform.position;

        public bool HasPopup => false;

        public void Setup(PlaceableOption option, CardinalDirection facing)
        {
            _option = option;
            SetFacingDirection(facing);
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 1f, 1f, k_SiteAlpha);

            FitCollider();
            QueueBuildJob();
        }

        public void CancelAndRefund()
        {
            if (_job != null) LaborManager.Instance?.Jobs?.Cancel(_job);

            if (ResourceInventory.Instance != null && BuildData != null && BuildData.RequiredResource != null)
            {
                foreach (ResourceAmount cost in BuildData.RequiredResource)
                    ResourceInventory.Instance.AddCapped(cost.Type, cost.Amount);
            }

            GridManager.Instance.Remove(GridPosition, Size);
        }

        private void QueueBuildJob()
        {
            LaborJobQueue jobs = LaborManager.Instance?.Jobs;

            if (jobs == null || BuildData == null)
            {
                Debug.LogWarning($"[ConstructionSite] {name} has no job queue or not buildable.");
                return;
            }

            _job = new LaborJob(JobType.Build, new RectInt(GridPosition, Size), BuildData.BuildWorkMinutes, BuildData.BuildEnergyCost)
            {
                IsValid = () => this != null,
                OnCompleted = (job, multiplier) => BuildComplete(),
                OnCancelled = _ => _job = null
            };

            jobs.Enqueue(_job);
        }

        private void BuildComplete()
        {
            _job = null;

            // place real structure and destroy site
            PlaceableOption option = _option;
            Vector2Int cell = GridPosition;
            CardinalDirection facing = FacingDirection;

            GridManager.Instance.Remove(cell, Size);
            StructureSpawner.SpawnStructure(option, cell, facing);
        }

        private void OnDisable()
        {
            PopupManager.Release(this);
        }

        private void OnDestroy()
        {
            if (_job != null) LaborManager.Instance?.Jobs?.Cancel(_job);
        }

        public void FillTooltip(TooltipViewModel tooltip)
        {
            tooltip.Head = _data != null ? _data.StructureName : "Construction";
            tooltip.AddLine("Under construction");
            tooltip.AddMinorLine(GetJobStatusText());
        }

        public PopupViewModel GetPopup() => null;

        public void OnPopupShown() { }

        public void OnPopupHidden() { }

        private string GetJobStatusText()
        {
            if (_job == null) return null;

            string workerName = _job.Worker != null ? _job.Worker.DisplayName : null;
            string progress = $"{_job.Progress * 100f:0}%";

            switch (_job.State)
            {
                case LaborJobState.Walking:
                    return $"Walking: {workerName} · {progress}";
                case LaborJobState.Working:
                    return $"Building: {workerName} {progress}{LaborManager.GetSlowedText(_job.Worker)}";
                default:
                    string waiting = LaborManager.Instance?.WaitingForMorningText ?? "Waiting for a builder";
                    return _job.WorkDone > 0f ? $"{waiting} · {progress}" : waiting;
            }
        }
    }
}
