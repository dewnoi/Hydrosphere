using System;

namespace Hydrosphere.UI
{
    public class RecruitPopupViewModel : PopupViewModel
    {
        public bool CanRecruit { get; set; }

        public Action Recruit { get; set; }
    }
}
