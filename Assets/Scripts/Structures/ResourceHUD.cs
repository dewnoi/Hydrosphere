using System.Collections.Generic;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Structures
{
    /// <summary>
    /// Draws a resource summary panel in the top-right corner.
    /// Auto-creates itself and ResourceInventory on scene load — no manual setup needed.
    /// </summary>
    public class ResourceHUD : MonoBehaviour
    {
        private static readonly ResourceType[] _displayedTypes =
        {
            ResourceType.Wood,
            ResourceType.Stone,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (ResourceInventory.Instance == null)
                new GameObject("ResourceInventory").AddComponent<ResourceInventory>();

            new GameObject("ResourceHUD").AddComponent<ResourceHUD>();
        }

        private void OnGUI()
        {
            ResourceInventory inventory = ResourceInventory.Instance;
            if (inventory == null) return;

            IReadOnlyList<ResourceAmount> required = PlacementController.IsActive
                ? PlacementController.Instance?.CurrentRequiredResource
                : null;

            float rowH   = 22f;
            float panelW = 150f;
            float panelH = rowH * (_displayedTypes.Length + 1);
            float x      = Screen.width - panelW - 10f;

            GUI.Box(new Rect(x, 10f, panelW, panelH), "");
            GUILayout.BeginArea(new Rect(x, 10f, panelW, panelH));
            GUILayout.Label("<b>Resources</b>");

            foreach (ResourceType type in _displayedTypes)
            {
                float amount = inventory.Get(type);
                float need   = GetRequiredAmount(required, type);

                GUILayout.Label(need > 0f
                    ? $"{type}:  {amount:F0}  (-{need:F0})"
                    : $"{type}:  {amount:F0}");
            }

            GUILayout.EndArea();
        }

        private static float GetRequiredAmount(IReadOnlyList<ResourceAmount> required, ResourceType type)
        {
            if (required == null) return 0f;

            foreach (ResourceAmount entry in required)
                if (entry.Type == type) return entry.Amount;

            return 0f;
        }
    }
}
