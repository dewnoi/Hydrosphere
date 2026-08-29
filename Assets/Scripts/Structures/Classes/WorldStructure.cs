using UnityEngine;

namespace WaterCity.Structures
{
    public abstract class WorldStructure : Structure
    {
        public bool IsGeneratable { get; protected set; } = true;
    }
}