namespace Hydrosphere.Labor
{
    public static class LaborSelection
    {
        private static LaborUnit _selected;
        private static LaborUnit _hovered;

        public static LaborUnit Selected => _selected;

        public static LaborUnit Hovered => _hovered;

        public static bool IsSelected(LaborUnit unit) => unit != null && _selected == unit;

        public static bool IsHovered(LaborUnit unit) => unit != null && _hovered == unit;

        public static void SetHovered(LaborUnit unit)
        {
            _hovered = unit;
        }

        public static void ClearHovered(LaborUnit unit)
        {
            if (_hovered == unit)
            {
                _hovered = null;
            }
        }

        public static void ToggleSelected(LaborUnit unit)
        {
            _selected = _selected == unit ? null : unit;
        }

        public static void ClearSelection()
        {
            _selected = null;
        }

        public static void Forget(LaborUnit unit)
        {
            if (_selected == unit)
            {
                _selected = null;
            }

            if (_hovered == unit)
            {
                _hovered = null;
            }
        }
    }
}
