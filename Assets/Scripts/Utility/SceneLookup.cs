using UnityEngine;

namespace Hydrosphere.Utility
{
    public static class SceneLookup
    {
        // Finds the only T in the scene. With more than one the pick could be wrong, so warn
        public static T FindOnly<T>(Component caller) where T : Component
        {
            T[] found = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            if (found.Length == 0) return null;

            if (found.Length > 1)
                Debug.LogWarning($"[{caller.GetType().Name}] Found {found.Length} {typeof(T).Name}s, using '{found[0].name}'. Link the right one if this is wrong", caller);

            return found[0];
        }
    }
}