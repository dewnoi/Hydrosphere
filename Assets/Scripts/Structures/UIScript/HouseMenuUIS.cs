using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Structures
{
    public class HouseMenuUIS : FloatingPopupUIS
    {
        public static HouseMenuUIS Instance { get; private set; }

        private ProgressBar _progress;
        private Button _setOutputButton;
        private Button _setInputButton;
        private Action _onSetInputClicked;
        private Action _onSetOutputClicked;

        protected override void Awake()
        {
            base.Awake();
            Instance = this;

            _progress = Document.rootVisualElement.Q<ProgressBar>("ProgressBar");

            _setOutputButton = Document.rootVisualElement.Q<Button>("Button1");
            _setInputButton = Document.rootVisualElement.Q<Button>("Button2");
            _setOutputButton.clicked += () => _onSetOutputClicked?.Invoke();
            _setOutputButton.text = "Out";
            _setOutputButton.style.backgroundColor = new Color(0.8f, 0, 0);
            _setInputButton.clicked += () => _onSetInputClicked?.Invoke();
            _setInputButton.text = "In";
            _setInputButton.style.backgroundColor = new Color( 0, 0.8f, 0);

            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowTooltip(Vector2 screenPosition, string head, string line1, string line2, float value, float lowValue, float highValue, bool isHouseEmpty)
        {
            _setInputButton.style.display = DisplayStyle.None;
            _setOutputButton.style.display = DisplayStyle.None;

            UpdateProgress(value, lowValue, highValue, isHouseEmpty);
            Show(screenPosition, head, line1, line2);
        }

        public void ShowMenu(Vector2 screenPosition, string head, string line1, string line2, float value, float lowValue, float highValue, bool isHouseEmpty,
            Action onSetInputClicked, Action onSetOutputClicked)
        {
            _onSetInputClicked = onSetInputClicked;
            _onSetOutputClicked = onSetOutputClicked;

            _setInputButton.style.display = DisplayStyle.Flex;
            _setOutputButton.style.display = DisplayStyle.Flex;

            UpdateProgress(value, lowValue, highValue, isHouseEmpty);
            Show(screenPosition, head, line1, line2);
        }

        private void UpdateProgress(float value, float lowValue, float highValue, bool isHouseEmpty)
        {
            if (isHouseEmpty)
            {
                _progress.style.display = DisplayStyle.None;
                return;
            }

            _progress.style.display = DisplayStyle.Flex;
            _progress.lowValue = lowValue;
            _progress.highValue = highValue;
            _progress.value = value;

            float range = Mathf.Max(highValue - lowValue, 0.0001f);
            _progress.title = $"{Mathf.RoundToInt((value - lowValue) / range * 100f)}%";
        }
    }
}
