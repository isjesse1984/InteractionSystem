using System;
using System.Collections.Generic;
using UnityEngine;

namespace Phoretell.InteractionSystem
{
    public enum InteractionChannel { Primary, Secondary }
    public enum InteractionGesture { Press, DoublePress, Hold, HoldRelease, Release }
    public enum InteractionPhase { Started, Updated, Executed, Completed, Cancelled, Failed }
    public enum CancellationReason { None, TargetLost, TargetChanged, Unavailable, Locked, Disabled, InputLost, Exception }
    public enum FocusPhase { Enter, Stay, Exit }

    public readonly struct ButtonState
    {
        public readonly bool Pressed, Held, Released;
        public ButtonState(bool pressed, bool held, bool released) { Pressed = pressed; Held = held; Released = released; }
    }
    public readonly struct InteractionInput
    {
        public readonly ButtonState Primary, Secondary;
        public InteractionInput(ButtonState primary, ButtonState secondary) { Primary = primary; Secondary = secondary; }
    }
    public interface IInteractionInputSource
    {
        InteractionInput ReadInput();
        string GetBindingLabel(InteractionChannel channel);
    }
    public interface IInteractionDetector { bool Detect(out InteractionHit hit); }
    public interface IInteractionTargetResolver { IInteractable Resolve(Collider collider); }
    public interface IInteractable
    {
        Component Owner { get; }
        bool IsAvailable { get; }
        string DisplayName { get; }
        void GetActions(in InteractionContext context, List<InteractionAction> results);
        void OnFocus(FocusPhase phase, in InteractionContext context);
    }
    public interface IInteractionCondition { bool Evaluate(in InteractionContext context, out string failureReason); }
    public interface IInteractionExecutor
    {
        void Begin(in InteractionContext context);
        void Tick(in InteractionContext context);
        void Complete(in InteractionContext context);
        void Cancel(in InteractionContext context, CancellationReason reason);
    }
    public readonly struct InteractionHit
    {
        public readonly IInteractable Target;
        public readonly GameObject GameObject;
        public readonly Vector3 Point, Normal;
        public readonly float Distance;
        public InteractionHit(IInteractable target, GameObject gameObject, Vector3 point, Vector3 normal, float distance)
        { Target = target; GameObject = gameObject; Point = point; Normal = normal; Distance = distance; }
    }
    public readonly struct InteractionContext
    {
        public readonly Interactor Interactor;
        public readonly IInteractable Target;
        public readonly InteractionAction Action;
        public readonly InteractionHit Hit;
        public readonly Transform Origin;
        public readonly Camera View;
        public readonly IInteractionInputSource InputSource;
        public readonly InteractionChannel Channel;
        public readonly InteractionGesture Gesture;
        public readonly double Time;
        public readonly float DeltaTime;
        public InteractionContext(Interactor interactor, InteractionHit hit, InteractionAction action, InteractionChannel channel,
            InteractionGesture gesture, double time, float deltaTime)
        {
            Interactor = interactor; Target = hit.Target; Hit = hit; Action = action; Channel = channel; Gesture = gesture;
            Time = time; DeltaTime = deltaTime; Origin = interactor ? interactor.transform : null;
            View = interactor ? interactor.View : null; InputSource = interactor ? interactor.InputSource : null;
        }
    }
    public readonly struct InteractionEvent
    {
        public readonly InteractionContext Context;
        public readonly InteractionPhase Phase;
        public readonly CancellationReason Cancellation;
        public readonly string Reason;
        public InteractionEvent(in InteractionContext context, InteractionPhase phase, string reason = null, CancellationReason cancellation = CancellationReason.None)
        { Context = context; Phase = phase; Reason = reason; Cancellation = cancellation; }
    }
    public static class InteractionVersion { public const string Current = "1.0.0"; }
    public static class InteractionTiming
    {
        public static float Safe(float value, float fallback, float minimum = 0f)
            => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, minimum, 3600f);
    }
}
