using UnityEngine;
namespace Phoretell.InteractionSystem
{
    [AddComponentMenu("Phoretell/Interaction System/Boolean Condition")]
    public sealed class BooleanCondition : MonoBehaviour, IInteractionCondition
    {
        public bool Allowed = true;
        public string FailureReason = "Unavailable";
        public bool Evaluate(in InteractionContext context, out string failureReason)
        { failureReason = Allowed ? null : FailureReason; return Allowed; }
        public void SetAllowed(bool value) => Allowed = value;
        public void Toggle() => Allowed = !Allowed;
    }
}
