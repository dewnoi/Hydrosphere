using System;

namespace Hydrosphere.UI
{
    public class WaterGatePopupViewModel : PopupViewModel
    {
        public int Step { get; set; }
        public int MaxStep { get; set; }

        public Action<int> SetStep { get; set; }
    }
}
