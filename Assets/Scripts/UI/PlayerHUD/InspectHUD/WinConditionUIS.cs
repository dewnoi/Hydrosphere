using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Hydrosphere.UI;

namespace Hydrosphere.Levels
{
    // Lists the level's conditions
    public class WinConditionUIS : HudUIS
    {
        private const string k_ContainerName = "WinningCondition";
        private const string k_TextName = "WinText";

        private const float k_RefreshSeconds = 0.25f;

        // UI_ConditionRow
        [SerializeField] private VisualTreeAsset _conditionRow;

        private sealed class ConditionRow
        {
            public VisualElement Root;
            public Label Text;
        }

        private VisualElement _container;
        private readonly List<ConditionRow> _rows = new List<ConditionRow>();

        protected override float RefreshSeconds => k_RefreshSeconds;

        protected override void Bind()
        {
            _container = Require<VisualElement>(k_ContainerName);

            if (_conditionRow == null)
            {
                Debug.LogError("[WinConditionUIS] Condition row template is not assigned.", this);
                _container = null;
            }
        }

        protected override void Unbind()
        {
            _container?.Clear();
            _rows.Clear();
            _container = null;
        }

        protected override void Refresh()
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

                SetLine(line++, BuildText(status.Condition));
            }

            // Rules must hold the whole time
            for (int i = 0; i < conditions.Count; i++)
            {
                ConditionStatus status = conditions[i];
                if (status.Condition.IsObjective) continue;

                SetLine(line++, BuildText(status.Condition));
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

        private void SetLine(int index, string text)
        {
            ConditionRow row = GetOrCreateRow(index);
            if (row == null) return;

            if (row.Text.text != text) row.Text.text = text;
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

            Label text = Require<Label>(k_TextName, item);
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