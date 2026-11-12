using System.Collections.Generic;
using Hydrosphere.Controller;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Hydrosphere.Structures
{
    [RequireComponent(typeof(UIDocument))]
    public class StateInfoBarUIS : MonoBehaviour
    {
        private static readonly ResourceType[] _displayedTypes =
        {
            ResourceType.Wood,
            ResourceType.Stone,
        };

        private UIDocument _document;
        private readonly Dictionary<ResourceType, Label> _labels = new Dictionary<ResourceType, Label>();

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            VisualElement root = _document.rootVisualElement;

            foreach (ResourceType type in _displayedTypes)
                _labels[type] = root.Q<Label>(type.ToString());

            // placeholde for now.
            Label levelLabel = root.Q<Label>("Level");
            levelLabel.text = SceneManager.GetActiveScene().name;
        }

        private void Update()
        {
            ResourceInventory inventory = ResourceInventory.Instance;
            if (inventory == null) return;

            IReadOnlyList<ResourceAmount> required = PlacementController.IsActive
                ? PlacementController.Instance?.CurrentRequiredResource
                : null;

            foreach (ResourceType type in _displayedTypes)
            {
                if (!_labels.TryGetValue(type, out Label label) || label == null) continue;

                int amount = inventory.Get(type);
                int capacity = StorageStructure.GetTotalCapacity(type);
                int need = GetRequiredAmount(required, type);

                label.text = need > 0
                    ? $"{type} : {amount}/{capacity} (-{need})"
                    : $"{type} : {amount}/{capacity}";
            }
        }

        private static int GetRequiredAmount(IReadOnlyList<ResourceAmount> required, ResourceType type)
        {
            if (required == null) return 0;

            for (int i = 0; i < required.Count; i++)
            {
                if (required[i].Type == type) return required[i].Amount;
            }

            return 0;
        }
    }
}
