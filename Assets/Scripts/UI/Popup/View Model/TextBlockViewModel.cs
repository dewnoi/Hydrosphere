using System.Collections.Generic;

namespace Hydrosphere.UI
{
    // Struct for text in UI
    public readonly struct TextLine
    {
        public readonly string Text;

        // flag for secondary-ish or minor detail
        public readonly bool IsMinor;

        public TextLine(string text, bool isMinor)
        {
            Text = text;
            IsMinor = isMinor;
        }
    }

    // A head and any number of lines, finished text only. Shared by tooltips and popups.
    public class TextBlockViewModel
    {
        private readonly List<TextLine> _lines = new List<TextLine>();

        public string Head { get; set; }
        public IReadOnlyList<TextLine> Lines => _lines;


        public void AddLine(string text) => Add(text, false);
        public void AddMinorLine(string text) => Add(text, true);

        // Clears the text only
        public void ClearText()
        {
            Head = null;
            _lines.Clear();
        }

        private void Add(string text, bool isMinor)
        {
            // Empty text is skipped
            if (string.IsNullOrEmpty(text)) return;
            _lines.Add(new TextLine(text, isMinor));
        }
    }
}
