using UnityEngine;

namespace Hydrosphere.Infiltration
{
    [CreateAssetMenu(menuName = "Hydrosphere/Infiltration Constants", fileName = "InfiltrationConstants")]
    public class InfiltrationConstants : ScriptableObject
    {
        [Header("Rate Multiplier")]
        [Tooltip("Raise it to make everything infiltrate faster, lower it to slow it down.")]
        [Min(0f)] public float RateMultiplier = 1f;

        [Header("Seepage into pits")]
        [Tooltip("How full the drainable part of a block must be to count as full.")]
        [Range(0.5f, 1f)] public float SeepageThreshold = 0.9f;

        [Tooltip("Smallest amount of water that is let out at once.")]
        [Min(0f)] public float MinSeepageBatch = 0.01f;

        [Tooltip("Size of pit that possible to occur.")]
        [Range(1, 64)] public int MaxRegionSize = 16;
    }
}