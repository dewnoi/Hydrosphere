using UnityEngine;

namespace Hydrosphere.Utility
{
    // One row of the stat table, share by every animal of that species and it read only
    public class AnimalStats
    {
        // Stat rule (consider remove to utility)
        public const int JOB_COUNT = 8;

        public const int MIN_PROFICIENCY = 1;

        public const int MAX_PROFICIENCY = 5;

        // Job order for ToArray and for UI label
        public static readonly string[] JOB_NAMES =
        {
            "Survey",
            "Farm",
            "Gather",
            "ChopWood",
            "Dig",
            "Construct",
            "Craft",
            "Maintain"
        };

        // Identity
        public AnimalSpecies Species { get; }

        public string DisplayName { get; }

        // Remove when have sprite
        public Color BodyColor { get; }

        // Stats
        public int Survey { get; }

        public int Farm { get; }

        public int Gather { get; }

        public int ChopWood { get; }

        public int Dig { get; }

        public int Construct { get; }

        public int Craft { get; }

        public int Maintain { get; }

        public AnimalStats(
            AnimalSpecies species,
            string displayName,
            Color bodyColor,
            int survey,
            int farm,
            int gather,
            int chopWood,
            int dig,
            int construct,
            int craft,
            int maintain)
        {
            Species = species;
            DisplayName = displayName;
            BodyColor = bodyColor;

            Survey = survey;
            Farm = farm;
            Gather = gather;
            ChopWood = chopWood;
            Dig = dig;
            Construct = construct;
            Craft = craft;
            Maintain = maintain;
        }

        // Stats as array
        public int[] ToArray()
        {
            return new[] { Survey, Farm, Gather, ChopWood, Dig, Construct, Craft, Maintain };
        }

    }
}