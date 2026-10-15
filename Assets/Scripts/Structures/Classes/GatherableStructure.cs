using System;
using Hydrosphere.Labor;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Structures
{
    public class GatherableStructure : WorldStructure, IGatherable
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)_data;

        private int _gatherAmount;
        private int _remainingGathers;

        private bool _isHovered;
        private bool _isMenuOpen;

        // Only one Gatherable is shown at a time.
        private static GatherableStructure _active;

        private GridManager _gridManager;

        // NOTE : even tho we pass as method, unity will somehow new Action(this.Gather)); behind our back so we store it as Action type.
        private Action _gatherAction;

        private void Awake()
        {
            _remainingGathers = UnityEngine.Random.Range(GatherData.MinGathers, GatherData.MaxGathers);
            _gatherAmount     = UnityEngine.Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
            _gridManager = FindFirstObjectByType<GridManager>();
            _gatherAction = Gather;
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
                CloseMenu();
                _gridManager?.Remove(GridPosition, Size);
                Destroy(gameObject);
            }
        }

        private void OnMouseEnter()
        {
            _isHovered = true;
            Activate();
        }

        private void OnMouseExit()
        {
            _isHovered = false;

            if (_isMenuOpen) return;

            if (_active == this)
            {
                GatherMenuUIS.Instance?.Hide();
                _active = null;
            }
        }

        // right-clicked toggles the gather menu
        private void OnMouseOver()
        {
            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive) return;

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                _isMenuOpen = !_isMenuOpen;
                if (_isMenuOpen) Activate();
            }
        }

        // Closing whichever other one's menu was open.
        private void Activate()
        {
            if (_active != null && _active != this)
                _active._isMenuOpen = false;

            _active = this;
        }

        private void CloseMenu()
        {
            _isMenuOpen = false;
            if (_active == this)
            {
                GatherMenuUIS.Instance?.Hide();
                _active = null;
            }
        }

        private void Update()
        {
            // Check null, only one instance of GatherUI show up.
            if (_active != this || GatherMenuUIS.Instance == null) return;

            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive)
            {
                CloseMenu();
                return;
            }

            if (_isMenuOpen)
            {
                UpdateMenu();
                CheckDismissClick();
            }
            else if (_isHovered)
            {
                UpdateTooltip();
            }
            else
            {
                GatherMenuUIS.Instance.Hide();
            }
        }

        private void CheckDismissClick()
        {
            bool dismissClick = Mouse.current.leftButton.wasPressedThisFrame
                              || (Mouse.current.rightButton.wasPressedThisFrame && !_isHovered);

            if (dismissClick && !GatherMenuUIS.Instance.ContainsScreenPoint(Mouse.current.position.ReadValue()))
            {
                _isMenuOpen = false;
                GatherMenuUIS.Instance.Hide();
            }
        }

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

        private Vector2 ScreenPosition() => Camera.main.WorldToScreenPoint(transform.position);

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

        private void FitCollider()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            if (sr != null && sr.sprite != null)
            {
                col.size = sr.sprite.bounds.size;
                col.offset = sr.sprite.bounds.center;
            }
        }
    }
}
