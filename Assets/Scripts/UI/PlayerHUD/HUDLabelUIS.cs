using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // HUD label that refreshes itself.
    public abstract class HudLabelUIS : HudUIS
    {
        private Label _label;
        private const float k_RefreshSeconds = 0.25f;

        // Cache for current string
        private string _shown;

        protected abstract string LabelName { get; }

        protected abstract string GetText();

        protected override float RefreshSeconds => k_RefreshSeconds;

        protected override void Bind()
        {
            _label = Require<Label>(LabelName);
            _shown = null;
        }

        protected override void Unbind()
        {
            _label = null;
        }

        protected override void Refresh()
        {
            if (_label == null) return;

            string text = GetText();
            if (text == _shown) return;

            _shown = text;
            _label.text = text;
        }
    }
}