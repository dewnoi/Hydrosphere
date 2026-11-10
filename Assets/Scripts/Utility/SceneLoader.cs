using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hydrosphere.Utility
{
    // unified scene loads so LevelSelect and Pause menu used the same logic.
    public static class SceneLoader
    {
        private static bool _isLoading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _isLoading = false;
        }

        public static bool TryLoad(string sceneName)
        {
            if (_isLoading) return false;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in Build Settings.");
                return false;
            }

            _isLoading = true;

            Time.timeScale = 1f;

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            operation.completed += _ => _isLoading = false;
            return true;
        }

        // Reload from initial state.
        public static bool TryReload()
        {
            return TryLoad(SceneManager.GetActiveScene().name);
        }
    }
}
