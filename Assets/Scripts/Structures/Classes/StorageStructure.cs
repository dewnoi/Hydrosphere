using System.Collections.Generic;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Structures
{
    public class StorageStructure : PlayerStructure, IPopupTarget
    {
        private StorageStructureData StorageData => (StorageStructureData)_data;

        private readonly Dictionary<ResourceType, int> _stored = new Dictionary<ResourceType, int>();

        private static readonly List<StorageStructure> _all = new List<StorageStructure>();

        public IReadOnlyList<ResourceAmount> RequiredResource => StorageData.RequiredResource;
        public int CapacityPerSlot => StorageData.CapacityPerSlot;

        private static readonly ResourceType[] k_TooltipTypes = { ResourceType.Wood, ResourceType.Stone };

        private void OnEnable() => _all.Add(this);

        private void OnDisable()
        {
            _all.Remove(this);
            PopupManager.Release(this);
        }

        private void OnDestroy()
        {
            PopupManager.Release(this);
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            FitCollider();
        }

        public Vector3 AnchorWorldPosition => transform.position;

        public void FillTooltip(TooltipViewModel tooltip)
        {
            tooltip.Head = _data.StructureName;

            for (int i = 0; i < k_TooltipTypes.Length; i++)
            {
                ResourceType type = k_TooltipTypes[i];
                int stored = ResourceInventory.Instance != null ? ResourceInventory.Instance.Get(type) : 0;
                tooltip.AddLine($"{type}: {stored}/{GetTotalCapacity(type)}");
            }
        }

        public bool HasPopup => false;
        public PopupViewModel GetPopup() => null;
        public void OnPopupHidden() { }

        // sum CapacityPerSlot from every placed storage structure
        public static int GetTotalCapacity(ResourceType type)
        {
            int total = 0;
            for (int i = 0; i < _all.Count; i++)
                total += _all[i].CapacityPerSlot;
            return total;
        }

        public int GetAmount(ResourceType type)
        {
            _stored.TryGetValue(type, out int amount);
            return amount;
        }

        public int GetAvailableSpace(ResourceType type)
            => CapacityPerSlot - GetAmount(type);


        // Adds as much as fits. Returns the overflow that couldn't be stored.
        public int AddResource(ResourceType type, int amount)
        {
            int space = GetAvailableSpace(type);
            int toStore = Mathf.Min(amount, space);
            _stored[type] = GetAmount(type) + toStore;
            return amount - toStore;
        }

        // Removes up to the requested amount. Returns how much was actually taken.
        public int RemoveResource(ResourceType type, int amount)
        {
            int available = GetAmount(type);
            int toRemove = Mathf.Min(amount, available);
            _stored[type] = available - toRemove;
            return toRemove;
        }

        public IReadOnlyDictionary<ResourceType, int> Stored => _stored;
    }
}
