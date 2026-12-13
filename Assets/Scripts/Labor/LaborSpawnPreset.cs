using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Labor
{
    [CreateAssetMenu(fileName = "LaborSpawnPreset", menuName = "Hydrosphere/Labor/Spawn Preset")]
    public class LaborSpawnPreset : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            // None = random
            [SerializeField] private LaborSpecies _species = LaborSpecies.None;
            [SerializeField] [Min(0)] private int _count = 1;
            [SerializeField] private LaborType _type = LaborType.Labor;

            public LaborSpecies Species => _species;
            public int Count => _count;
            public LaborType Type => _type;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => _entries;

        public bool IsEmpty => TotalCount == 0;

        public int TotalCount
        {
            get
            {
                int total = 0;
                if (_entries == null) return total;

                foreach (Entry entry in _entries)
                {
                    total += entry.Count;
                }
                return total;
            }
        }
    }
}
