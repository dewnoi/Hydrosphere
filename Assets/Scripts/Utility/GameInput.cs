using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    // unified flag every world controller checks this before reading mouse or keyboard.
    public static class GameInput
    {
        private static readonly HashSet<object> _blockSources = new HashSet<object>();

        public static bool IsBlocked => _blockSources.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _blockSources.Clear();
        }

        public static void Block(object source)
        {
            if (source != null) _blockSources.Add(source);
        }

        public static void Unblock(object source)
        {
            if (source != null) _blockSources.Remove(source);
        }
    }
}
