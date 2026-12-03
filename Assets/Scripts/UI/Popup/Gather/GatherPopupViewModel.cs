using System;

namespace Hydrosphere.UI
{
    public class GatherPopupViewModel : PopupViewModel
    {
        public bool CanGather { get; set; }

        public bool HasJob { get; set; }

        public Action Gather { get; set; }

        public Action Cancel { get; set; }
    }
}
