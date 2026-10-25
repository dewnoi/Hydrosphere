using System;
using Hydrosphere.Labor;
using Hydrosphere.Controller;
using Hydrosphere.Utility;
using UnityEngine;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Structures
{
    public class GatherableStructure : WorldStructure, IGatherable
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)_data;

        private int _gatherAmount;
        private int _remainingGathers;

        private GridManager _gridManager;

        // NOTE : even tho we pass as method, unity will somehow new Action(this.Gather)); behind our back so we store it as Action type.
        private Action _gatherAction;
        private PopupMenuGate<GatherableStructure> _popupGate;

        private void Awake()
        {
            _remainingGathers = UnityEngine.Random.Range(GatherData.MinGathers, GatherData.MaxGathers);
            _gatherAmount     = UnityEngine.Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
            _gridManager = FindFirstObjectByType<GridManager>();
            _gatherAction = Gather;
            _popupGate = new PopupMenuGate<GatherableStructure>(() => GatherMenuUIS.Instance, UpdateMenu, UpdateTooltip, toggleOnRightClick: true);
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            FitCollider();
        }

        public ResourceType GatherType => GatherData.GatherType;
        public int GatherAmount        => _gatherAmount;
        public JobType RequiredJob     => GatherData.RequiredJob;

        public void OnGathered()
        {
            _remainingGathers--;
            if (_remainingGathers <= 0)
            {
                _popupGate.Close();
                _gridManager?.Remove(GridPosition, Size);
                Destroy(gameObject);
            }
        }

        private void OnMouseEnter() => _popupGate.OnMouseEnter();
        private void OnMouseExit()  => _popupGate.OnMouseExit();

        // right-clicked toggles the gather menu
        private void OnMouseOver()
            => _popupGate.OnMouseOver(TilePickerController.IsInteractionBlocked);

        private void Update()
            => _popupGate.Update(TilePickerController.IsInteractionBlocked);

        private void UpdateTooltip()
        {
            (string mainDetail, string extraDetail) = GetGatherStatusText();
            GatherMenuUIS.Instance.ShowTooltip(ScreenPosition(), GatherType.ToString(), mainDetail, extraDetail);
        }

        private void UpdateMenu()
        {
            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);
            bool canGather = worker != null && HasStorageRoom();

            (string mainDetail, string extraDetail) = GetGatherStatusText();
            GatherMenuUIS.Instance.ShowMenu(ScreenPosition(), GatherType.ToString(), mainDetail, extraDetail, canGather, _gatherAction);
        }

        private void Gather()
        {
            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);
            if (worker == null || !HasStorageRoom()) return;

            int rawAmount = Mathf.RoundToInt(_gatherAmount * LaborManager.Instance.GetProficiencyMultiplier(RequiredJob));
            ResourceInventory.Instance.AddCapped(GatherType, rawAmount);

            OnGathered();
        }

        private Vector2 ScreenPosition()
            => Camera.main != null ? Camera.main.WorldToScreenPoint(transform.position) : Vector2.zero;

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
