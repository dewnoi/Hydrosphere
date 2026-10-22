using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Structures
{
    public class WaterPurifierMenuUIS : FloatingPopupUIS
    {
        public static WaterPurifierMenuUIS Instance { get; private set; }

        private ProgressBar _progressBar;
        private Button _setOutputButton;
        private Button _setInputButton;
        private Action _onSetInputClicked;
        private Action _onSetOutputClicked;

        protected override void Awake()
        {
            base.Awake();
            Instance = this;

            _progressBar = Document.rootVisualElement.Q<ProgressBar>("ProgressBar");

            _setOutputButton = Document.rootVisualElement.Q<Button>("Button1");
            _setInputButton = Document.rootVisualElement.Q<Button>("Button2");
            _setOutputButton.clicked += () => _onSetOutputClicked?.Invoke();
            _setOutputButton.text = "Out";
            _setOutputButton.style.backgroundColor = new Color(0.8f, 0, 0);
            _setInputButton.clicked += () => _onSetInputClicked?.Invoke();
            _setInputButton.text = "In";
            _setInputButton.style.backgroundColor = new Color(0, 0.8f, 0);

            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowTooltip(Vector2 screenPosition, string head, string line1, string line2)
        {
            _setInputButton.style.display = DisplayStyle.None;
            _setOutputButton.style.display = DisplayStyle.None;
            _progressBar.style.display = DisplayStyle.None;

            Show(screenPosition, head, line1, line2);
        }

        public void ShowMenu(Vector2 screenPosition, string head, string line1, string line2,
            Action onSetInputClicked, Action onSetOutputClicked)
        {
            _onSetInputClicked = onSetInputClicked;
            _onSetOutputClicked = onSetOutputClicked;

            _setInputButton.style.display = DisplayStyle.Flex;
            _setOutputButton.style.display = DisplayStyle.Flex;

            Show(screenPosition, head, line1, line2);
        }
    }
}
