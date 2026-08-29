using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    // All species data in one place, ask here for stat of any species
    // Static table for now, move to ScriptableObject when balance guy is not the code guy
    public static class AnimalCatalog
    {
        // Remove when have sprite
        private static readonly Color SHEEP_COLOR = new Color(0.90f, 0.90f, 0.86f);
        private static readonly Color EAGLE_COLOR = new Color(0.85f, 0.72f, 0.30f);
        private static readonly Color BEAVER_COLOR = new Color(0.55f, 0.38f, 0.26f);
        private static readonly Color MONKEY_COLOR = new Color(0.85f, 0.55f, 0.30f);
        private static readonly Color HORSE_COLOR = new Color(0.45f, 0.55f, 0.75f);
        private static readonly Color GORILLA_COLOR = new Color(0.35f, 0.35f, 0.40f);

        // Stat table. Column order: Survey Farm Gather ChopWood Dig Construct Craft Maintain
        // New row must be 20 point total and every cell 1 to 5
        private static readonly Dictionary<AnimalSpecies, AnimalStats> TABLE =
            new Dictionary<AnimalSpecies, AnimalStats>
            {
                {
                    AnimalSpecies.Sheep,
                    new AnimalStats(AnimalSpecies.Sheep, "Sheep", SHEEP_COLOR,
                        2, 4, 3, 1, 2, 3, 3, 2)
                },
                {
                    AnimalSpecies.Eagle,
                    new AnimalStats(AnimalSpecies.Eagle, "Eagle", EAGLE_COLOR,
                        5, 1, 5, 1, 1, 1, 3, 3)
                },
                {
                    AnimalSpecies.Beaver,
                    new AnimalStats(AnimalSpecies.Beaver, "Beaver", BEAVER_COLOR,
                        2, 1, 2, 5, 5, 2, 2, 1)
                },
                {
                    AnimalSpecies.Monkey,
                    new AnimalStats(AnimalSpecies.Monkey, "Monkey", MONKEY_COLOR,
                        3, 1, 3, 2, 1, 2, 4, 4)
                },
                {
                    AnimalSpecies.Horse,
                    new AnimalStats(AnimalSpecies.Horse, "Horse", HORSE_COLOR,
                        3, 5, 5, 1, 2, 2, 1, 1)
                },
                {
                    AnimalSpecies.Gorilla,
                    new AnimalStats(AnimalSpecies.Gorilla, "Gorilla", GORILLA_COLOR,
                        2, 1, 3, 5, 3, 4, 1, 1)
                }
            };

        // Copy of the key, only for random pick. Nobody outside can ask by index
        private static AnimalSpecies[] speciesKeys;

        // For other to read
        public static int Count => TABLE.Count;

        public static IReadOnlyCollection<AnimalSpecies> AllSpecies => TABLE.Keys;

        public static IReadOnlyCollection<AnimalStats> AllStats => TABLE.Values;

        // Warn instead of crash when species not in table
        public static AnimalStats Get(AnimalSpecies species)
        {
            if (TABLE.TryGetValue(species, out AnimalStats stats))
            {
                return stats;
            }

            Debug.LogWarning($"[AnimalCatalog] No stats found for species {species}");
            return null;
        }

        // Only way to pick a species without naming it
        public static AnimalSpecies GetRandomSpecies()
        {
            buildKeysIfNeeded();
            return speciesKeys[Random.Range(0, speciesKeys.Length)];
        }

        // Build once on first use
        private static void buildKeysIfNeeded()
        {
            if (speciesKeys != null)
            {
                return;
            }

            speciesKeys = new AnimalSpecies[TABLE.Count];
            TABLE.Keys.CopyTo(speciesKeys, 0);
        }
    }
}