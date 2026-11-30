using UnityEngine;
namespace Phoretell.InteractionSystem
{
    [AddComponentMenu("Phoretell/Interaction System/Target Reference")]
    public sealed class InteractionTargetReference : MonoBehaviour
    {
        [Tooltip("Component implementing IInteractable. Overrides parent lookup for this collider.")]
        public MonoBehaviour Target;
    }
}
