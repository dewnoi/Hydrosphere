using UnityEngine;

namespace Hydrosphere.Levels
{
    public enum ConditionKind
    {
        Rule,       // False = immediately fail
        Objective   // goal that can tick and untick, all ticked = win
    }

    public abstract class WinCondition : ScriptableObject
    {
        [SerializeField] private ConditionKind _kind = ConditionKind.Rule;

        [SerializeField] [TextArea] private string _description = "Require you to...";

        [SerializeField] [TextArea] private string _failText = "Requirement not met";

        public ConditionKind Kind => _kind;
        public bool IsObjective => _kind == ConditionKind.Objective;
        public string Description => _description;
        public string FailText => _failText;

        public bool Evaluate() => IsMet();

        // Optional live value for the objective UI
        public virtual string GetProgressText() => null;

        protected abstract bool IsMet();
    }
}
