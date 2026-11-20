namespace Hydrosphere.Flood
{
    public enum FloodLevel
    {
        None,
        Shallow,
        Deep,
        Submerged
    }

    // Now 3 levels, maybe change when main flood system is implemented
    // Noted: only temporary, wait for main flood system
    public static class FloodThresholds
    {
        private const float k_ShallowAt = 0.01f;
        private const float k_DeepAt = 0.5f;
        private const float k_SubmergedAt = 0.99f;

        public static FloodLevel GetLevel(float floodValue)
        {
            if (floodValue >= k_SubmergedAt) return FloodLevel.Submerged;
            if (floodValue >= k_DeepAt) return FloodLevel.Deep;
            if (floodValue >= k_ShallowAt) return FloodLevel.Shallow;
            
            return FloodLevel.None;
        }

        private static FloodLevel GetFloodLevel(float fraction)
        {
            if (fraction >= k_SubmergedAt) return FloodLevel.Submerged;
            if (fraction >= k_DeepAt) return FloodLevel.Deep;
            if (fraction >= k_ShallowAt) return FloodLevel.Shallow;
            return FloodLevel.None;
        }
    }
}