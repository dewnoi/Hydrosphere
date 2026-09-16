namespace Hydrosphere.Utility
    {
    public static class SortingOrders
    {
        public const int k_Base = 1000;
        public const int k_RowStep = 10;

        public static int FromCellY(int cellY) => k_Base - cellY * k_RowStep;
    }
}