using UnityEngine;

namespace Hydrosphere.Levels
{
    // Remembers the level the player picked, kept across scene loads
    public static class LevelSession
    {
        public static LevelData Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Current = null;
        }

        public static void Select(LevelData level)
        {
            Current = level;
        }

        public static void Clear()
        {
            Current = null;
        }
    }
}
