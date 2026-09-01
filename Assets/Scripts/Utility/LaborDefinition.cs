using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Utility
{
    [CreateAssetMenu(fileName = "LaborDefinition", menuName = "Hydrosphere/CreateLaborSpecies")]
    public class LaborDefinition : ScriptableObject
    {
        // Returned when this species has no value for that job
        private const int MISSING_STAT = 0;

        [System.Serializable]
        public class StatEntry
        {
            [SerializeField] private JobType job;
            [SerializeField] private int value;

            public JobType Job => job;
            public int Value => value;

            public StatEntry(JobType newJob, int newValue)
            {
                job = newJob;
                value = newValue;
            }
        }

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private LaborSpecies species = LaborSpecies.None;
        [SerializeField] private string displayName = "Unknown";

        // Remove when have sprite
        [SerializeField] private Color bodyColor = Color.white;

        [Header("Stats")]
        [SerializeField] private List<StatEntry> stats = new List<StatEntry>();

        // Built from the list on first read
        private Dictionary<JobType, int> statLookup;

        // For other to read
        public LaborSpecies Species => species;

        public string DisplayName => displayName;

        public Color BodyColor => bodyColor;

        // Ask stat by job name
        public int GetStat(JobType job)
        {
            if (job == JobType.None)
            {
                Debug.LogWarning($"[LaborDefinition] asked {displayName} for job None", this);
                return MISSING_STAT;
            }

            BuildLookupIfNeeded();

            if (statLookup.TryGetValue(job, out int value))
            {
                return value;
            }

            Debug.LogWarning($"[LaborDefinition] {displayName} has no stat for job {job}", this);
            return MISSING_STAT;
        }

        private void BuildLookupIfNeeded()
        {
            if (statLookup != null)
            {
                return;
            }

            statLookup = new Dictionary<JobType, int>();

            foreach (StatEntry entry in stats)
            {
                statLookup[entry.Job] = entry.Value;
            }
        }

        private void OnValidate()
        {
            statLookup = null;
        }   
    }
}
