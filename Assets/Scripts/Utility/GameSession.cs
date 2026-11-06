using UnityEngine;
using UnityEngine.SceneManagement;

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
        public static SessionType Type => SessionTypeMarker.Current != null ? SessionTypeMarker.Current.Type : SessionType.None;

        public static void WarnIfNoMarker()
        {
            if (SessionTypeMarker.Current == null)
            {
                Debug.LogWarning($"[GameSession] No SessionTypeMarker in scene '{SceneManager.GetActiveScene().name}'.");
            }
        }

    }
}
