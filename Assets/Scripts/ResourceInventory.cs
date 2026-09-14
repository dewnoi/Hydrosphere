using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

/// <summary>
/// Tracks the player's collected resources.
/// Add this component to any persistent GameObject in the scene.
/// </summary>
public class ResourceInventory : MonoBehaviour
{
    public static ResourceInventory Instance { get; private set; }

    private readonly Dictionary<ResourceType, float> _resources = new Dictionary<ResourceType, float>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public float Get(ResourceType type)
    {
        _resources.TryGetValue(type, out float amount);
        return amount;
    }

    public void Add(ResourceType type, float amount)
    {
        _resources[type] = Get(type) + amount;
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

    public IReadOnlyDictionary<ResourceType, float> All => _resources;
}
