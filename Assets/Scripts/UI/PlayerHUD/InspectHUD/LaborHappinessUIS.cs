using Hydrosphere.UI;

namespace Hydrosphere.Labor
{
    public class LaborHappinessUIS : HudLabelUIS
    {
        private const string k_LabelName = "LaborHappinessLabel";
        private const string k_NoValue = "Labor Happiness: --";
        private const float k_PercentScale = 100f;

        protected override string LabelName => k_LabelName;

        protected override string GetText()
        {
            LaborManager manager = LaborManager.Instance;
            if (manager == null) return k_NoValue;

            return $"Labor Happiness: {manager.GetAverageLaborHappiness() * k_PercentScale:0}%";
        }
    }
}