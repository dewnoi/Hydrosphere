using System;

namespace Hydrosphere.UI
{
    public class GatherPopupViewModel : PopupViewModel
    {
        public bool CanGather { get; set; }

        public Action Gather { get; set; }
    }
}
