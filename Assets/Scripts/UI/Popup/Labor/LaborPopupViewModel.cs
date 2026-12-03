using System;

namespace Hydrosphere.UI
{
    public class LaborPopupViewModel : PopupViewModel
    {
        public bool CanMoveHouse { get; set; }

        public Action MoveHouse { get; set; }
    }
}
