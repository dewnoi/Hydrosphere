using System;
using UnityEngine;

namespace Hydrosphere.Structures
{
    // A kind of structure a level starts with, and how many
    [Serializable]
    public class StructureSpawn
    {
        public GameObject Prefab;
        public StructureData Data;
        [Min(1)] public int Count = 1;
    }
}
