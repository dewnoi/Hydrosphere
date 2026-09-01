using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    // Load every Labor asset 
    public static class LaborCatalog
    {
        // Returned when the species is not in the table
        private const int MISSING_STAT = 0;

        // Folder under any Resources folder
        private const string ASSET_FOLDER = "Labor";

        private static Dictionary<LaborSpecies, LaborDefinition> table;

        // For testing random labor
        private static LaborSpecies[] speciesKeys;

        // For other to read
        public static int Count
        {
            get
            {
                LoadIfNeeded();
                return table.Count;
            }
        }

        public static IReadOnlyCollection<LaborSpecies> AllSpecies
        {
            get
            {
                LoadIfNeeded();
                return table.Keys;
            }
        }

        public static IReadOnlyCollection<LaborDefinition> AllDefinitions
        {
            get
            {
                LoadIfNeeded();
                return table.Values;
            }
        }

        // Want all stat (specify species)
        public static LaborDefinition Get(LaborSpecies species)
        {
            LoadIfNeeded();

            if (table.TryGetValue(species, out LaborDefinition definition))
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
                return MISSING_STAT;
            }

            return definition.GetStat(job);
        }

        // For testing random labor
        public static LaborSpecies GetRandomSpecies()
        {
            BuildKeysIfNeeded();
            return speciesKeys[Random.Range(0, speciesKeys.Length)];
        }

        // Read every asset in the folder, once per play
        private static void LoadIfNeeded()
        {
            if (table != null)
            {
                return;
            }

            table = new Dictionary<LaborSpecies, LaborDefinition>();

            LaborDefinition[] loaded = Resources.LoadAll<LaborDefinition>(ASSET_FOLDER);

            foreach (LaborDefinition definition in loaded)
            {
                if (definition.Species == LaborSpecies.None)
                {
                    Debug.LogWarning($"[LaborCatalog] {definition.name} has no species set", definition);
                    continue;
                }

                // Two asset with the same species, the second one would win silently
                if (table.ContainsKey(definition.Species))
                {
                    Debug.LogWarning($"[LaborCatalog] {definition.Species} already loaded, skip {definition.name}", definition);
                    continue;
                }

                table.Add(definition.Species, definition);
            }

            if (table.Count == 0)
            {
                Debug.LogWarning($"[LaborCatalog] No definition found in Resources/{ASSET_FOLDER}");
            }
        }

        // For testing random labor
        private static void BuildKeysIfNeeded()
        {
            if (speciesKeys != null)
            {
                return;
            }

            LoadIfNeeded();

            speciesKeys = new LaborSpecies[table.Count];
            table.Keys.CopyTo(speciesKeys, 0);
        }
    }
}