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

        private readonly GatherPopupViewModel _popupViewModel = new GatherPopupViewModel();

        private void Awake()
        {
            _remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers + 1);
            _gatherAmount = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount + 1);

            _popupViewModel.Gather = Gather;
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
            _popupViewModel.CanGather = worker != null && HasStorageRoom();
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

        private void Gather()
        {
            if (ResourceInventory.Instance == null)
            {
                Debug.LogError("[GatherableStructure] ResourceInventory is missing.");
                return;
            }

            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);
            if (worker == null || !HasStorageRoom()) return;

            int rawAmount = Mathf.RoundToInt(_gatherAmount * LaborManager.Instance.GetProficiencyMultiplier(RequiredJob));
            // excess resource gathered will be removed
            ResourceInventory.Instance.AddCapped(GatherType, rawAmount);

            OnGathered();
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

            if (stored >= capacity)
                return ("Storage full", $"({stored}/{capacity})");

            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);

            if (worker != null)
            {
                float multiplier = LaborManager.Instance.GetProficiencyMultiplier(RequiredJob);
                int finalAmount = Mathf.RoundToInt(_gatherAmount * multiplier);
                return ($"{finalAmount}", $"via {worker.DisplayName} (x{multiplier:0.00})");
            }

            return ($"{_gatherAmount}", $"Require {Jobs.GetName(RequiredJob)}");
        }
    }
}
