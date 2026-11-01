namespace Hydrosphere.GridSystem
{
    // Two heights of one column, found in one scan from the top.
    // Ground ignores water: blocks and structures stand on it.
    // Top is the highest filled cell, ground or water: what the player sees from above.
    public readonly struct ColumnHeights
    {
        public readonly int Ground;
        public readonly int Top;

        public ColumnHeights(int ground, int top)
        {
            Ground = ground;
            Top = top;
        }

        // Water sits above the ground, so the top cell is water.
        public bool IsFlooded => Top > Ground;
    }
}
