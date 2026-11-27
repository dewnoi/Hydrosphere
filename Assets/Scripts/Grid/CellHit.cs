using UnityEngine;

namespace Hydrosphere.GridSystem
{
    // Which face of a block the mouse is over
    public enum CellFace
    {
        X,
        Y,
        Z
    }

    public readonly struct CellHit
    {
        public readonly Vector2Int Column;
        public readonly CellFace Face;
        public readonly int Level;
        public readonly Vector2Int NeighborColumn;

        public CellHit(Vector2Int column, CellFace face, int level, Vector2Int neighborColumn)
        {
            Column = column;
            Face = face;
            Level = level;
            NeighborColumn = neighborColumn; // Self column incase pick top cell
        }

        public bool IsSide => Face != CellFace.Z;

        public Vector2Int PlaceColumn => IsSide ? NeighborColumn : Column;
    }
}