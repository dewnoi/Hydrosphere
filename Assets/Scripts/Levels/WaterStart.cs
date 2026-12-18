using System;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Levels
{
    // Share of a full water block, in percent
    public enum WaterLevel
    {
        Empty = 0,
        Quarter = 25,
        Half = 50,
        Full = 100
    }

    // An area of columns that starts with water on top of the ground
    [Serializable]
    public class WaterStart
    {
        public Vector2Int Origin;
        public Vector2Int Size = Vector2Int.one;
        public WaterLevel Level = WaterLevel.Full;

        public float Amount => (int)Level / 100f * GridCell.FullWater;

        public IEnumerable<Vector2Int> Columns
        {
            get
            {
                int width = Mathf.Max(1, Size.x);
                int height = Mathf.Max(1, Size.y);

                for (int x = 0; x < width; x++)
                    for (int y = 0; y < height; y++)
                        yield return new Vector2Int(Origin.x + x, Origin.y + y);
            }
        }
    }
}
