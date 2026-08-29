using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    // Labor stat class
    public class LaborStats
    {
        // Returned when the species has no value for that job
        private const int MISSING_STAT = 0;

        // Identity
        public LaborSpecies Species { get; }

        public string DisplayName { get; }

        // Remove when have sprite
        public Color BodyColor { get; }

        // All stat of this species, read only
        public IReadOnlyDictionary<JobType, int> Stats => stats;

        private readonly Dictionary<JobType, int> stats;

        public LaborStats(
            LaborSpecies species,
            string displayName,
            Color bodyColor,
            Dictionary<JobType, int> jobStats)
        {
            Species = species;
            DisplayName = displayName;
            BodyColor = bodyColor;

            // Copy so the caller cannot edit this row later
            stats = new Dictionary<JobType, int>();

            if (jobStats == null)
            {
                return;
            }

            foreach (KeyValuePair<JobType, int> entry in jobStats)
            {
                stats[entry.Key] = entry.Value;
            }
        }

        // Ask stat by job name
        public int GetStat(JobType job)
        {
            if (stats.TryGetValue(job, out int value))
            {
                return value;
            }

            Debug.LogWarning($"[LaborStats] {DisplayName} has no stat for job {job}");
            return MISSING_STAT;
        }
    }
}