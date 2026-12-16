using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Structures
{
    [CreateAssetMenu(fileName = "StructureSetPreset", menuName = "Hydrosphere/Structures/Structure Set")]
    public class StructureSetPreset : ScriptableObject
    {
        [SerializeField] private List<StructureData> _structures = new List<StructureData>();

        public IReadOnlyList<StructureData> Structures => _structures;

        public bool IsEmpty
        {
            get
            {
                if (_structures == null) return true;

                foreach (StructureData data in _structures)
                {
                    if (data != null) return false;
                }
                return true;
            }
        }
    }
}
