using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    // unified Handler for ESC or back input
    // Push to List when open and Remove when close.
    // Require to have IBackHandler interface contract.
    public static class BackStack
    {
        private static readonly List<IBackHandler> _handlers = new List<IBackHandler>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _handlers.Clear();
        }

        public static void Push(IBackHandler handler)
        {
            if (handler == null) return;

            // Remove first before Add, avoid duplicate.
            _handlers.Remove(handler);
            _handlers.Add(handler);
        }

        public static void Remove(IBackHandler handler)
        {
            _handlers.Remove(handler);
        }

        // Asks the top handler to close itself.
        public static bool TryHandleBack()
        {
            while (_handlers.Count > 0)
            {
                IBackHandler top = _handlers[_handlers.Count - 1];

                // a way to handle a destroyed Unity object when it is not a real null.
                if (top is Object unityObject && unityObject == null)
                {
                    _handlers.RemoveAt(_handlers.Count - 1);
                    continue;
                }

                top.HandleBack();
                return true;
            }

            return false;
        }
    }
}
