using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Q<T> with logging if something wrong
    public static class UIQuery
    {
        public static T Require<T>(VisualElement root, string name, string owner) where T : VisualElement
        {
            if (root == null)
            {
                Debug.LogError($"[{owner}] Can't find '{name}', root is null");
                return null;
            }

            T element = root.Q<T>(name);
            if (element == null) Debug.LogError($"[{owner}] Missing UI element '{name}' of type {typeof(T).Name}");
            return element;
        }
    }
}
