using UnityEngine;

namespace Hydrosphere.Utility
{
    // Level or City-building (Free play)
    public enum SessionType
    {
        None,
        Level,
        FreePlay
    }

    public static class GameSession
    {
        public static SessionType Type { get; set; } = SessionType.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Type = SessionType.None;
        }
    }
}
