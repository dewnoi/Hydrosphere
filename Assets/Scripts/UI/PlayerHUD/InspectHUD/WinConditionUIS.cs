using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    [RequireComponent(typeof(UIDocument))]
    public class WinConditionUIS : MonoBehaviour
    {
        private const string k_ContainerName = "WinningCondition";

        private const float k_FirstLineTop = 25f;
        private const float k_LineSpacing = 25f;

        [SerializeField] private Color _pendingColor = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Color _doneColor = new Color(0.75f, 1f, 0.82f);

        private UIDocument _document;
        private VisualElement _container;
        private readonly List<Label> _labels = new List<Label>();

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void Start()
        {
            VisualElement root = _document.rootVisualElement;
            if (root == null) return;

            _container = UIQuery.Require<VisualElement>(root, k_ContainerName, GetType().Name);

            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (_container == null) return;

            WinningManager winning = WinningManager.Instance;
            if (winning == null || !winning.IsReady)
            {
                HideFrom(0);
                return;
            }

            int line = 0;

            int survived = winning.DayRequired - winning.DaysLeft;
            SetLine(line++, $"- Survived for {survived}/{winning.DayRequired} day(s)", winning.DaysLeft <= 0);

            HideFrom(line);
        }

        private void SetLine(int index, string text, bool isDone)
        {
            Label label = GetOrCreateLabel(index);

            if (label.text != text) label.text = text;
            label.style.color = isDone ? _doneColor : _pendingColor;
            label.style.display = DisplayStyle.Flex;
        }

        private Label GetOrCreateLabel(int index)
        {
            while (_labels.Count <= index)
                _labels.Add(CreateLabel(_labels.Count));

            return _labels[index];
        }

        private Label CreateLabel(int index)
        {
            Label label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("text");
            label.style.top = k_FirstLineTop + k_LineSpacing * index;
            _container.Add(label);
            return label;
        }

        private void HideFrom(int index)
        {
            for (int i = index; i < _labels.Count; i++)
                _labels[i].style.display = DisplayStyle.None;
        }
    }
}