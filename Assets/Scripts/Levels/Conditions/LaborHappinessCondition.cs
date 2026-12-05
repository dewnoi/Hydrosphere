using Hydrosphere.Labor;
using UnityEngine;

namespace Hydrosphere.Levels
{
    [CreateAssetMenu(fileName = "LaborHappinessCondition", menuName = "Hydrosphere/Win Conditions/Labor Happiness")]
    public class LaborHappinessCondition : WinCondition
    {
        [SerializeField] [Range(0f, 1f)] private float _minAverageHappiness = 0.3f;

        protected override bool IsMet()
        {
            LaborManager manager = LaborManager.Instance;
            return manager != null && manager.GetAverageLaborHappiness() >= _minAverageHappiness;
        }

        public override string GetProgressText()
        {
            LaborManager manager = LaborManager.Instance;
            return manager != null ? $"Now: {Mathf.RoundToInt(manager.GetAverageLaborHappiness() * 100f)}%" : null;
        }
    }
}
