using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Structures
{
    public class GatherMenuUI : FloatingPopupUI
    {
        public static GatherMenuUI Instance { get; private set; }

        private Button _gatherButton;
        private Action _onGatherClicked;

        protected override void Awake()
        {
            base.Awake();
            Instance = this;

            _gatherButton = Document.rootVisualElement.Q<Button>();
            _gatherButton.clicked += () => _onGatherClicked?.Invoke();

            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowTooltip(Vector2 screenPosition, string resourceType, string mainDetail, string extraDetail)
        {
            _gatherButton.style.display = DisplayStyle.None;
            Show(screenPosition, resourceType, mainDetail, extraDetail);
        }

        public void ShowMenu(Vector2 screenPosition, string resourceType, string mainDetail, string extraDetail, bool canGather, Action onGather)
        {
            _onGatherClicked = onGather;
            Show(screenPosition, resourceType, mainDetail, extraDetail);

            _gatherButton.SetEnabled(canGather);
            _gatherButton.style.display = canGather ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
