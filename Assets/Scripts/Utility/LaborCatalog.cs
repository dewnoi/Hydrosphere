using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    // Static table for now, move to ScriptableObject when implement game mechanic
    public static class LaborCatalog
    {
        // Returned when the species is not in the table
        private const int MISSING_STAT = 0;

        // Remove when have sprite
        private static readonly Color SHEEP_COLOR = new Color(0.90f, 0.90f, 0.86f);
        private static readonly Color EAGLE_COLOR = new Color(0.85f, 0.72f, 0.30f);
        private static readonly Color BEAVER_COLOR = new Color(0.55f, 0.38f, 0.26f);
        private static readonly Color MONKEY_COLOR = new Color(0.85f, 0.55f, 0.30f);
        private static readonly Color HORSE_COLOR = new Color(0.45f, 0.55f, 0.75f);
        private static readonly Color GORILLA_COLOR = new Color(0.35f, 0.35f, 0.40f);

        // Stat table, value, and their job name
        private static readonly Dictionary<LaborSpecies, LaborStats> TABLE =
            new Dictionary<LaborSpecies, LaborStats>
            {
                {
                    LaborSpecies.Sheep,
                    new LaborStats(LaborSpecies.Sheep, "Sheep", SHEEP_COLOR,
                        new Dictionary<JobType, int>
                        {
                            { JobType.Survey, 2 },
                            { JobType.Farm, 4 },
                            { JobType.Gather, 3 },
                            { JobType.ChopWood, 1 },
                            { JobType.Dig, 2 },
                            { JobType.Construct, 3 },
                            { JobType.Craft, 3 },
                            { JobType.Maintain, 2 }
                        })
                },
                {
                    LaborSpecies.Eagle,
                    new LaborStats(LaborSpecies.Eagle, "Eagle", EAGLE_COLOR,
                        new Dictionary<JobType, int>
                        {
                            { JobType.Survey, 5 },
                            { JobType.Farm, 1 },
                            { JobType.Gather, 5 },
                            { JobType.ChopWood, 1 },
                            { JobType.Dig, 1 },
                            { JobType.Construct, 1 },
                            { JobType.Craft, 3 },
                            { JobType.Maintain, 3 }
                        })
                },
                {
                    LaborSpecies.Beaver,
                    new LaborStats(LaborSpecies.Beaver, "Beaver", BEAVER_COLOR,
                        new Dictionary<JobType, int>
                        {
                            { JobType.Survey, 2 },
                            { JobType.Farm, 1 },
                            { JobType.Gather, 2 },
                            { JobType.ChopWood, 5 },
                            { JobType.Dig, 5 },
                            { JobType.Construct, 2 },
                            { JobType.Craft, 2 },
                            { JobType.Maintain, 1 }
                        })
                },
                {
                    LaborSpecies.Monkey,
                    new LaborStats(LaborSpecies.Monkey, "Monkey", MONKEY_COLOR,
                        new Dictionary<JobType, int>
                        {
                            { JobType.Survey, 3 },
                            { JobType.Farm, 1 },
                            { JobType.Gather, 3 },
                            { JobType.ChopWood, 2 },
                            { JobType.Dig, 1 },
                            { JobType.Construct, 2 },
                            { JobType.Craft, 4 },
                            { JobType.Maintain, 4 }
                        })
                },
                {
                    LaborSpecies.Horse,
                    new LaborStats(LaborSpecies.Horse, "Horse", HORSE_COLOR,
                        new Dictionary<JobType, int>
                        {
                            { JobType.Survey, 3 },
                            { JobType.Farm, 5 },
                            { JobType.Gather, 5 },
                            { JobType.ChopWood, 1 },
                            { JobType.Dig, 2 },
                            { JobType.Construct, 2 },
                            { JobType.Craft, 1 },
                            { JobType.Maintain, 1 }
                        })
                },
                {
                    LaborSpecies.Gorilla,
                    new LaborStats(LaborSpecies.Gorilla, "Gorilla", GORILLA_COLOR,
                        new Dictionary<JobType, int>
                        {
                            { JobType.Survey, 2 },
                            { JobType.Farm, 1 },
                            { JobType.Gather, 3 },
                            { JobType.ChopWood, 5 },
                            { JobType.Dig, 3 },
                            { JobType.Construct, 4 },
                            { JobType.Craft, 1 },
                            { JobType.Maintain, 1 }
                        })
                }
            };

        // For testing random labor
        private static LaborSpecies[] speciesKeys;

        // For other to read
        public static int Count => TABLE.Count;

        public static IReadOnlyCollection<LaborSpecies> AllSpecies => TABLE.Keys;

        public static IReadOnlyCollection<LaborStats> AllStats => TABLE.Values;

        // Want all stat (specify species)
        public static LaborStats Get(LaborSpecies species)
        {
            if (TABLE.TryGetValue(species, out LaborStats stats))
            {
                return stats;
            }

            Debug.LogWarning($"[LaborCatalog] No stats found for species {species}");
            return null;
        }

        // Want only one stat (specify species, and jobname)
        public static int GetStat(LaborSpecies species, JobType job)
        {
            LaborStats stats = Get(species);

            if (stats == null)
            {
                return MISSING_STAT;
            }

            return stats.GetStat(job);
        }

        // For testing random labor
        public static LaborSpecies GetRandomSpecies()
        {
            buildKeysIfNeeded();
            return speciesKeys[Random.Range(0, speciesKeys.Length)];
        }

        // For testing random labor
        private static void buildKeysIfNeeded()
        {
            if (speciesKeys != null)
            {
                return;
            }

            speciesKeys = new LaborSpecies[TABLE.Count];
            TABLE.Keys.CopyTo(speciesKeys, 0);
        }
    }
}