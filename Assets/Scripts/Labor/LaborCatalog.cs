using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Labor
{
    // Load every Labor asset
    public static class LaborCatalog
    {
        // Returned when the species is not in the table
        private const int k_MissingStat = 0;

        // Folder under any Resources folder
        private const string k_AssetFolder = "Labor";

        private static Dictionary<LaborSpecies, LaborDefinition> _table;

        private static LaborSpecies[] _speciesKeys;

        // clear the cache each Play to pick up labor asset changes
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _table = null;
            _speciesKeys = null;
        }

        // For other to read
        public static int Count
        {
            get
            {
                LoadIfNeeded();
                return _table.Count;
            }
        }

        public static IReadOnlyCollection<LaborSpecies> AllSpecies
        {
            get
            {
                LoadIfNeeded();
                return _table.Keys;
            }
        }

        public static IReadOnlyCollection<LaborDefinition> AllDefinitions
        {
            get
            {
                LoadIfNeeded();
                return _table.Values;
            }
        }

        // Want all stat (specify species)
        public static LaborDefinition Get(LaborSpecies species)
        {
            LoadIfNeeded();

            if (_table.TryGetValue(species, out LaborDefinition definition))
            {
                return definition;
            }

            Debug.LogWarning($"[LaborCatalog] No definition found for species {species}");
            return null;
        }

        // Want only one stat (specify species, and jobname)
        public static int GetStat(LaborSpecies species, JobType job)
        {
            LaborDefinition definition = Get(species);

            if (definition == null)
            {
                return k_MissingStat;
            }

            return definition.GetStat(job);
        }

        // For testing random labor
        public static LaborSpecies GetRandomSpecies()
        {
            BuildKeysIfNeeded();

            if (_speciesKeys.Length == 0)
            {
                Debug.LogWarning("[LaborCatalog] No species to pick from");
                return LaborSpecies.None;
            }
            
            return _speciesKeys[Random.Range(0, _speciesKeys.Length)];
        }

        // Read every asset in the folder, once per play
        private static void LoadIfNeeded()
        {
            if (_table != null)
            {
                return;
            }

            _table = new Dictionary<LaborSpecies, LaborDefinition>();

            LaborDefinition[] loaded = Resources.LoadAll<LaborDefinition>(k_AssetFolder);

            foreach (LaborDefinition definition in loaded)
            {
                if (definition.Species == LaborSpecies.None)
                {
                    Debug.LogWarning($"[LaborCatalog] {definition.name} has no species set", definition);
                    continue;
                }

                // Two assets with the same species, the second one would win silently
                if (_table.ContainsKey(definition.Species))
                {
                    Debug.LogWarning($"[LaborCatalog] {definition.Species} already loaded, skip {definition.name}", definition);
                    continue;
                }

                _table.Add(definition.Species, definition);
            }

            if (_table.Count == 0)
            {
                Debug.LogWarning($"[LaborCatalog] No definition found in Resources/{k_AssetFolder}");
            }
        }

        // For testing random labor
        private static void BuildKeysIfNeeded()
        {
            if (_speciesKeys != null)
            {
                return;
            }

            LoadIfNeeded();

            _speciesKeys = new LaborSpecies[_table.Count];
            _table.Keys.CopyTo(_speciesKeys, 0);
        }
    }
}