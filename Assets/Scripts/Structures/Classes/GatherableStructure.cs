using Hydrosphere.Labor;
using Hydrosphere.Utility;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.UI;

namespace Hydrosphere.Structures
{
    public class GatherableStructure : WorldStructure, IGatherable, IPopupTarget
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)_data;

        private int _gatherAmount;
        private int _remainingGathers;

        // One gather job at a time, null when none is queued or running
        private LaborJob _job;

        private readonly GatherPopupViewModel _popupViewModel = new GatherPopupViewModel();

        private void Awake()
        {
            _remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers + 1);
            _gatherAmount = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount + 1);

            _popupViewModel.Gather = Gather;
            _popupViewModel.Cancel = CancelGather;
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            FitCollider();
        }

        private void OnDisable()
        {
            PopupManager.Release(this);
        }

        private void OnDestroy()
        {
            if (_job != null) LaborManager.Instance?.Jobs?.Cancel(_job);
        }

        public Vector3 AnchorWorldPosition => transform.position;

        public void FillTooltip(TooltipViewModel tooltip)
        {
            (string mainDetail, string extraDetail) = GetGatherStatusText();
            tooltip.Head = GatherType.ToString();
            tooltip.AddLine(mainDetail);
            tooltip.AddMinorLine(extraDetail);
        }

        public bool HasPopup => true;

        public PopupViewModel GetPopup()
        {
            (string mainDetail, string extraDetail) = GetGatherStatusText();
            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);

            _popupViewModel.ClearText();
            _popupViewModel.Head = GatherType.ToString();
            _popupViewModel.AddLine(mainDetail);
            _popupViewModel.AddMinorLine(extraDetail);
            _popupViewModel.CanGather = _job == null && worker != null && HasStorageRoom();
            _popupViewModel.HasJob = _job != null;
            return _popupViewModel;
        }

        public void OnPopupShown() { }
        public void OnPopupHidden() { }

        public ResourceType GatherType => GatherData.GatherType;
        public int GatherAmount        => _gatherAmount;
        public JobType RequiredJob     => GatherData.RequiredJob;

        public void OnGathered()
        {
            _remainingGathers--;
            if (_remainingGathers <= 0)
            {
                if (GridManager.Instance != null) GridManager.Instance.Remove(GridPosition, Size);
                Destroy(gameObject);
            }
        }

        // Queue a gather job, the best idle labor walks here
        private void Gather()
        {
            if (ResourceInventory.Instance == null)
            {
                Debug.LogError("[GatherableStructure] ResourceInventory is missing.");
                return;
            }

            LaborJobQueue jobs = LaborManager.Instance?.Jobs;
            if (jobs == null || _job != null || !HasStorageRoom()) return;

            _job = new LaborJob(RequiredJob, GridPosition, GatherData.GatherWorkMinutes, GatherData.GatherEnergyCost)
            {
                // Cancelled once storage fills
                IsValid = () => this != null && HasStorageRoom(),
                OnCompleted = OnGatherCompleted,
                OnCancelled = _ => _job = null
            };

            jobs.Enqueue(_job);
        }

        // At any state, drop job, clear progress
        private void CancelGather()
        {
            if (_job == null) return;

            LaborManager.Instance?.Jobs?.Cancel(_job);
        }

        // Output is fixed but better labor is faster and spends less energy
        private void OnGatherCompleted(LaborJob job, float multiplier)
        {
            _job = null;

            if (ResourceInventory.Instance == null) return;

            // excess resource gathered will be removed
            int added = ResourceInventory.Instance.AddCapped(GatherType, _gatherAmount);

            if (added > 0) OnGathered();
        }

        // Gathering is gated by storage.
        private bool HasStorageRoom()
        {
            int capacity = StorageStructure.GetTotalCapacity(GatherType);
            int stored = ResourceInventory.Instance != null ? ResourceInventory.Instance.Get(GatherType) : 0;
            return capacity > 0 && stored < capacity;
        }

        // return two line of complete strings. UI part should not know about game data.
        private (string mainDetail, string extraDetail) GetGatherStatusText()
        {
            int capacity = StorageStructure.GetTotalCapacity(GatherType);
            int stored = ResourceInventory.Instance != null ? ResourceInventory.Instance.Get(GatherType) : 0;

            if (capacity <= 0)
                return ("No storage built", null);

            if (_job != null)
                return GetJobStatusText();

            if (stored >= capacity)
                return ("Storage full", $"({stored}/{capacity})");

            LaborManager manager = LaborManager.Instance;
            if (manager == null || manager.FindBestWorker(RequiredJob) == null)
                return ($"{_gatherAmount}", $"Require {Jobs.GetName(RequiredJob)}");

            LaborUnit worker = manager.FindBestAvailableWorker(RequiredJob);
            if (worker == null)
                return ($"{_gatherAmount}", "Everyone able is busy or exhausted");

            float cost = GatherData.GatherEnergyCost / LaborManager.GetMultiplier(worker, RequiredJob);
            string overworked = worker.EnergyZone == LaborEnergyZone.Overworked ? " · overworked!" : "";
            return ($"{_gatherAmount}", $"{worker.DisplayName}: {cost:0} energy{overworked}");
        }

        // NOTE : Might change
        private (string mainDetail, string extraDetail) GetJobStatusText()
        {
            string workerName = _job.Worker != null ? _job.Worker.DisplayName : null;

            switch (_job.State)
            {
                case LaborJobState.Walking:
                    return ($"Walking: {workerName}", null);
                case LaborJobState.Working:
                    return ($"Gathering: {workerName} {_job.Progress * 100f:0}%{LaborManager.GetSlowedText(_job.Worker)}", null);
                default:
                    return ("Queued", LaborManager.Instance?.WaitingForMorningText ?? "Waiting for a free labor");
            }
        }
    }
}
