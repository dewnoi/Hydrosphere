using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    // Lists the level's conditions under the "Quest" title: objectives, the time limit, then the rules.
    [RequireComponent(typeof(UIDocument))]
    public class WinConditionUIS : MonoBehaviour
    {
        private const string k_ContainerName = "WinningCondition";

        private const float k_FirstLineTop = 25f;
        private const float k_LineSpacing = 25f;

        private const float k_RefreshSeconds = 0.25f;

        [SerializeField] private Color _pendingColor = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Color _doneColor = new Color(0.75f, 1f, 0.82f);
        [SerializeField] private Color _brokenColor = new Color(1f, 0.5f, 0.5f);

        private UIDocument _document;
        private VisualElement _container;
        private readonly List<Label> _labels = new List<Label>();
        private float _refreshTimer;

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
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;

            _refreshTimer = k_RefreshSeconds;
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

            IReadOnlyList<ConditionStatus> conditions = winning.Conditions;
            int line = 0;

            // Goals first
            for (int i = 0; i < conditions.Count; i++)
            {
                ConditionStatus status = conditions[i];
                if (!status.Condition.IsObjective) continue;

                SetLine(line++, BuildText(status.Condition), status.IsMet ? _doneColor : _pendingColor);
            }

            // Time limit
            if (winning.HasTimeLimit)
            {
                SetLine(line++, $"- Time left: {winning.DaysLeft} day(s)", _pendingColor);
            }
            else
            {
                int survived = winning.DayRequired - winning.DaysLeft;
                SetLine(line++, $"- Survive {survived}/{winning.DayRequired} day(s)", winning.DaysLeft <= 0 ? _doneColor : _pendingColor);
            }

            // Rules must hold the whole time
            for (int i = 0; i < conditions.Count; i++)
            {
                ConditionStatus status = conditions[i];
                if (status.Condition.IsObjective) continue;

                SetLine(line++, BuildText(status.Condition), status.IsMet ? _pendingColor : _brokenColor);
            }

            HideFrom(line);
        }

        private static string BuildText(WinCondition condition)
        {
            string progress = condition.GetProgressText();

            return string.IsNullOrEmpty(progress)
                ? $"- {condition.Description}"
                : $"- {condition.Description} ({progress})";
        }

        private void SetLine(int index, string text, Color color)
        {
            Label label = GetOrCreateLabel(index);

            if (label.text != text) label.text = text;
            label.style.color = color;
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