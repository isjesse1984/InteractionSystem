using UnityEngine;
namespace Phoretell.InteractionSystem
{
    [AddComponentMenu("Phoretell/Interaction System/Manual Input")]
    public sealed class ManualInteractionInput : MonoBehaviour, IInteractionInputSource
    {
        public string PrimaryLabel = "Primary", SecondaryLabel = "Secondary";
        readonly bool[] held = new bool[2], pressed = new bool[2], released = new bool[2];
        public void SetPrimary(bool down) => Set(0, down);
        public void SetSecondary(bool down) => Set(1, down);
        void Set(int index, bool down) { if (down == held[index]) return; held[index] = down; if (down) pressed[index] = true; else released[index] = true; }
        public InteractionInput ReadInput()
        {
            var value = new InteractionInput(new ButtonState(pressed[0], held[0], released[0]), new ButtonState(pressed[1], held[1], released[1]));
            pressed[0] = pressed[1] = released[0] = released[1] = false; return value;
        }
        public string GetBindingLabel(InteractionChannel channel) => channel == InteractionChannel.Primary ? PrimaryLabel : SecondaryLabel;
        void OnDisable() { for (int i = 0; i < 2; i++) held[i] = pressed[i] = released[i] = false; }
    }
}
