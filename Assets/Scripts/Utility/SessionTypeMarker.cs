using UnityEngine;

namespace Hydrosphere.Utility
{
    // In-scene marker
    [DefaultExecutionOrder(-100)]
    public class SessionTypeMarker : MonoBehaviour
    {
        public static SessionTypeMarker Current { get; private set; }

        [SerializeField] private SessionType _type = SessionType.Level;

        public SessionType Type => _type;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Current = null;
        }

        private void Awake()
        {
            // .scene help get scene the object belong to, incase of marker from other scene still exist
            if (Current != null && Current != this && Current.gameObject.scene == gameObject.scene)
            {
                Debug.LogWarning($"[SessionTypeMarker] More than one marker ( using gameObject name{Current.gameObject.name} ).");
            }
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
