using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    // Lists the level's conditions
    [RequireComponent(typeof(UIDocument))]
    public class WinConditionUIS : MonoBehaviour
    {
        private const string k_ContainerName = "WinningCondition";
        private const string k_TextName = "WinText";

        private const float k_RefreshSeconds = 0.25f;

        // UI_ConditionRow
        [SerializeField] private VisualTreeAsset _conditionRow;

        [SerializeField] private Color _pendingColor = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Color _doneColor = new Color(0.75f, 1f, 0.82f);

        private sealed class ConditionRow
        {
            public VisualElement Root;
            public Label Text;
        }

        private UIDocument _document;
        private VisualElement _container;
        private float _refreshTimer;
        private readonly List<ConditionRow> _rows = new List<ConditionRow>();

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
        }

        private void Start()
        {
            VisualElement root = _document.rootVisualElement;
            if (root == null) return;

            _container = UIQuery.Require<VisualElement>(root, k_ContainerName, GetType().Name);

            if (_conditionRow == null)
            {
                Debug.LogError("[WinConditionUIS] Condition row template is not assigned.", this);
                _container = null;
                return;
            }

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

            // Rules must hold the whole time
            for (int i = 0; i < conditions.Count; i++)
            {
                ConditionStatus status = conditions[i];
                if (status.Condition.IsObjective) continue;

                SetLine(line++, BuildText(status.Condition), _pendingColor);
            }

            HideFrom(line);
        }

        private static string BuildText(WinCondition condition)
        {
            string progress = condition.GetProgressText();

            return string.IsNullOrEmpty(progress)
                ? $"{condition.Description}"
                : $"{condition.Description} ({progress})";
        }

        private void SetLine(int index, string text, Color color)
        {
            ConditionRow row = GetOrCreateRow(index);
            if (row == null) return;

            if (row.Text.text != text) row.Text.text = text;
            row.Text.style.color = color;
            row.Root.style.display = DisplayStyle.Flex;
        }

        private ConditionRow GetOrCreateRow(int index)
        {
            while (_rows.Count <= index)
            {
                ConditionRow row = CreateRow();
                if (row == null) return null;

                _rows.Add(row);
            }

            return _rows[index];
        }

        private ConditionRow CreateRow()
        {
            TemplateContainer item = _conditionRow.Instantiate();
            item.pickingMode = PickingMode.Ignore;

            Label text = UIQuery.Require<Label>(item, k_TextName, GetType().Name);
            if (text == null) return null;

            _container.Add(item);
            return new ConditionRow { Root = item, Text = text };
        }

        private void HideFrom(int index)
        {
            for (int i = index; i < _rows.Count; i++)
                _rows[i].Root.style.display = DisplayStyle.None;
        }
    }
}