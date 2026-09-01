using UnityEngine;

namespace Hydrosphere.Structures
{
    public abstract class WorldStructure : Structure
    {
        public bool IsGeneratable { get; protected set; } = true;
    }
}