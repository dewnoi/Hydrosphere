using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class TextBlockView
    {
        private const string k_LineClass = "hs-info-line";
        private const string k_MinorLineClass = "hs-info-line-minor";

        private readonly Label _head;
        private readonly VisualElement _linesContainer;


        private readonly List<Label> _lineLabels = new List<Label>();

        public TextBlockView(Label head, VisualElement linesContainer)
        {
            _head = head;
            _linesContainer = linesContainer;
        }

        public void Show(TextBlockViewModel viewModel)
        {
            if (_head != null)
            {
                bool hasHead = !string.IsNullOrEmpty(viewModel.Head);
                _head.text = hasHead ? viewModel.Head : string.Empty;
                _head.style.display = hasHead ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (_linesContainer == null) return;
            IReadOnlyList<TextLine> lines = viewModel.Lines;

            // Only add if not enought
            while (_lineLabels.Count < lines.Count)
            {
                Label label = new Label();
                label.pickingMode = PickingMode.Ignore;
                label.AddToClassList(k_LineClass);
                _linesContainer.Add(label);
                _lineLabels.Add(label);
            }

            // disable excess line
            for (int i = 0; i < _lineLabels.Count; i++)
            {
                Label label = _lineLabels[i];
                bool isUsed = i < lines.Count;
                label.style.display = isUsed ? DisplayStyle.Flex : DisplayStyle.None;
                if (!isUsed) continue;

                label.text = lines[i].Text;
                label.EnableInClassList(k_MinorLineClass, lines[i].IsMinor);
            }
        }
    }
}
