using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using System;

namespace Hydrosphere.Labor
{
    [CreateAssetMenu(fileName = "LaborDefinition", menuName = "Hydrosphere/CreateLaborSpecies")]
    public class LaborDefinition : ScriptableObject
    {
        // Returned when this species has no value for that job
        private const int k_MissingStat = 0;

        [System.Serializable]
        public class StatEntry
        {
            [SerializeField] private JobType _job;
            [SerializeField] private int _value;

            public JobType Job => _job;
            public int Value => _value;

            public StatEntry(JobType job, int value)
            {
                _job = job;
                _value = value;
            }
        }

        // Inspector bar and declare init value
        [Header("Identity")]
        [SerializeField] private LaborSpecies _species;
        [SerializeField] private string _displayName = "Unknown";

        // Remove when have sprite
        [SerializeField] private Color _bodyColor = Color.white;
        [SerializeField] private Sprite _sprite = null;

        [Header("Energy")]
        [Tooltip("Full energy bar of this species.")]
        [SerializeField] [Min(1f)] private float _maxEnergy = 100f;

        [Header("Recruit")]
        [Tooltip("Resources spent to recruit a wild one of this species.")]
        [SerializeField] private List<ResourceAmount> _recruitCost = new List<ResourceAmount>();

        [Header("Stats")]
        [SerializeField] private List<StatEntry> _stats = new List<StatEntry>();

        // Built from the list on first read
        private Dictionary<JobType, int> _statLookup;

        // For other to read
        public LaborSpecies Species => _species;

        public string DisplayName => _displayName;

        public Color BodyColor => _bodyColor;

        public Sprite Sprite => _sprite;

        public float MaxEnergy => _maxEnergy;

        public IReadOnlyList<ResourceAmount> RecruitCost => _recruitCost;

        // Ask stat by job name
        public int GetStat(JobType job)
        {
            if (job == JobType.None)
            {
                Debug.LogWarning($"[LaborDefinition] asked {_displayName} for job None", this);
                return k_MissingStat;
            }

            BuildLookupIfNeeded();

            if (_statLookup.TryGetValue(job, out int value))
            {
                return value;
            }

            Debug.LogWarning($"[LaborDefinition] {_displayName} has no stat for job {job}", this);
            return k_MissingStat;
        }

        private void BuildLookupIfNeeded()
        {
            if (_statLookup != null)
            {
                return;
            }

            _statLookup = new Dictionary<JobType, int>();

            foreach (StatEntry entry in _stats)
            {
                _statLookup[entry.Job] = entry.Value;
            }
        }

        private void OnValidate()
        {
            _statLookup = null;
        }   
    }
}