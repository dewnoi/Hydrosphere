using Hydrosphere.Labor;
using UnityEngine;

namespace Hydrosphere.Levels
{
    [CreateAssetMenu(fileName = "LaborCountCondition", menuName = "Hydrosphere/Win Conditions/Labor Count")]
    public class LaborCountCondition : WinCondition
    {
        [SerializeField] [Min(1)] private int _minLaborCount = 1;

        protected override bool IsMet()
        {
            LaborManager manager = LaborManager.Instance;
            return manager != null && manager.GetLaborCount() >= _minLaborCount;
        }

        public override string GetProgressText()
        {
            LaborManager manager = LaborManager.Instance;
            return manager != null ? $"Labor: {manager.GetLaborCount()}" : null;
        }
    }
}
