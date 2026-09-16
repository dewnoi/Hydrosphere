using System.Collections.Generic;
using Hydrosphere.Structures;
using Hydrosphere.Utility;
using UnityEngine;

/// <summary>
/// Tracks the player's collected resources.
/// Add this component to any persistent GameObject in the scene.
/// </summary>
public class ResourceInventory : MonoBehaviour
{
    public static ResourceInventory Instance { get; private set; }

    private readonly Dictionary<ResourceType, int> _resources = new Dictionary<ResourceType, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public int Get(ResourceType type)
    {
        _resources.TryGetValue(type, out int amount);
        return amount;
    }

    public void Add(ResourceType type, int amount)
    {
        _resources[type] = Get(type) + amount;
    }

    // add resource to Storage without exceed the capacity. and return amount actually added.
    public int AddCapped(ResourceType type, int amount)
    {
        int capacity = StorageStructure.GetTotalCapacity(type);
        int space = Mathf.Max(capacity - Get(type), 0);
        int finalAmount = Mathf.Min(amount, space);

        if (finalAmount > 0)
            Add(type, finalAmount);

        return finalAmount;
    }

    public bool CanAfford(IReadOnlyList<ResourceAmount> cost)
    {
        if (cost == null) return true;
        foreach (ResourceAmount req in cost)
            if (Get(req.Type) < req.Amount) return false;
        return true;
    }

    public bool TrySpend(IReadOnlyList<ResourceAmount> cost)
    {
        if (!CanAfford(cost)) return false;
        foreach (ResourceAmount req in cost)
            _resources[req.Type] = Get(req.Type) - req.Amount;
        return true;
    }

    public IReadOnlyDictionary<ResourceType, int> All => _resources;
}
