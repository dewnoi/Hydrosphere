using UnityEngine;

namespace Hydrosphere.Utility
{
    // In-scene marker
    [DefaultExecutionOrder(-100)]
    public class SessionTypeMarker : MonoBehaviour
    {
        [SerializeField] private SessionType _type = SessionType.Level;

        private void Awake()
        {
            GameSession.Type = _type;
        }
    }
}
