using System;

namespace Hydrosphere.UI
{
    public class WaterPortPopupViewModel : PopupViewModel
    {
        public bool HasProgress { get; set; }

        public float Progress { get; set; }
        public string ProgressTitle { get; set; }

        public Action PickInput { get; set; }
        public Action PickOutput { get; set; }
    }
}
