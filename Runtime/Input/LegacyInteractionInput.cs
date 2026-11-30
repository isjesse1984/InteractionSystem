using UnityEngine;
namespace Phoretell.InteractionSystem
{
    [AddComponentMenu("Phoretell/Interaction System/Legacy Input")]
    public sealed class LegacyInteractionInput : MonoBehaviour, IInteractionInputSource
    {
        public KeyCode Primary = KeyCode.E;
        public KeyCode Secondary = KeyCode.Q;
        public InteractionInput ReadInput()
        {
            if (!isActiveAndEnabled) return default;
#if ENABLE_LEGACY_INPUT_MANAGER
            return new InteractionInput(Read(Primary), Read(Secondary));
#else
            return default;
#endif
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        static ButtonState Read(KeyCode key) => new ButtonState(UnityEngine.Input.GetKeyDown(key), UnityEngine.Input.GetKey(key), UnityEngine.Input.GetKeyUp(key));
#endif
        public string GetBindingLabel(InteractionChannel channel) => (channel == InteractionChannel.Primary ? Primary : Secondary).ToString();
    }
}
