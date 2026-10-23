using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Continuously rotating <ui:Image>.
    // Negative rotation-speed = counter-clockwise.

    [UxmlElement]
    public partial class SpinningImage : Image
    {
        [UxmlAttribute("rotation-speed")]
        public float RotationSpeed { get; set; } = 10f;

        private float _angle;
        private IVisualElementScheduledItem _scheduledItem;

        public SpinningImage()
        {
            RegisterCallback<AttachToPanelEvent>(_ => _scheduledItem = schedule.Execute(Tick).Every(16));
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                _scheduledItem?.Pause();
                _scheduledItem = null;
            });
        }

        private void Tick(TimerState state)
        {
            float deltaSeconds = state.deltaTime / 1000f;
            _angle = Mathf.Repeat(_angle + RotationSpeed * deltaSeconds, 360f);
            style.rotate = new Rotate(_angle);
        }
    }
}
