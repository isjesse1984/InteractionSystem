using UnityEngine;
namespace Phoretell.InteractionSystem.Examples
{
    public enum DemoMechanismKind { Door, Pickup, Button, Drawer }
    /// <summary>Example gameplay, deliberately outside the core assembly.</summary>
    public sealed class DemoMechanism : MonoBehaviour, IInteractionExecutor
    {
        public DemoMechanismKind Kind;
        public Transform MovingPart;
        public float Speed = 60;
        public string Description = "A configurable interaction example.";
        public int PressCount { get; private set; }
        public int KnockCount { get; private set; }
        public int HoldCount { get; private set; }
        public bool Moving { get; private set; }
        public string Status { get; private set; } = "Ready";
        float amount, direction = 1;
        Vector3 initialPosition;
        Quaternion initialRotation;
        void Awake() { if (!MovingPart) MovingPart = transform; initialPosition = MovingPart.localPosition; initialRotation = MovingPart.localRotation; }
        public void Begin(in InteractionContext context)
        {
            if (context.Gesture == InteractionGesture.Release) { Moving = false; return; }
            if (context.Channel == InteractionChannel.Secondary || (Kind == DemoMechanismKind.Pickup && context.Gesture == InteractionGesture.Hold))
            { Status = Description; return; }
            if (context.Gesture == InteractionGesture.DoublePress) { KnockCount++; Status = "Knock, knock"; return; }
            if (context.Gesture == InteractionGesture.Hold) { HoldCount++; direction = amount >= .5f ? -1 : 1; Moving = true; Status = "Moving manually"; return; }
            PressCount++;
            if (Kind == DemoMechanismKind.Pickup) { Status = "Picked up"; gameObject.SetActive(false); return; }
            amount = amount >= .5f ? 0 : 1; Apply(); Status = Kind == DemoMechanismKind.Button ? "Activated " + PressCount + " times" : amount > 0 ? "Open" : "Closed";
        }
        public void Tick(in InteractionContext context)
        { if (!Moving) return; amount = Mathf.Clamp01(amount + direction * Speed / 90 * context.DeltaTime); Apply(); }
        public void Complete(in InteractionContext context) { Moving = false; }
        public void Cancel(in InteractionContext context, CancellationReason reason) { Moving = false; Status = "Cancelled: " + reason; }
        void Apply()
        {
            if (!MovingPart) return;
            if (Kind == DemoMechanismKind.Door) MovingPart.localRotation = initialRotation * Quaternion.Euler(0, amount * 90, 0);
            else if (Kind == DemoMechanismKind.Drawer) MovingPart.localPosition = initialPosition + Vector3.back * amount * .7f;
            else if (Kind == DemoMechanismKind.Button) MovingPart.localScale = Vector3.one * (amount > 0 ? .8f : 1);
        }
    }
}
