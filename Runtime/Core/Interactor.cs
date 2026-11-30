using System;
using System.Collections.Generic;
using UnityEngine;

namespace Phoretell.InteractionSystem
{
    [DisallowMultipleComponent, AddComponentMenu("Phoretell/Interaction System/Interactor")]
    public sealed class Interactor : MonoBehaviour
    {
        public MonoBehaviour InputComponent;
        public MonoBehaviour DetectorComponent;
        public Camera View;
        [Min(.01f)] public float DoublePressWindow = .25f;
        [SerializeField] bool locked;
        public IInteractionInputSource InputOverride { get; set; }
        public IInteractionDetector DetectorOverride { get; set; }
        public IInteractionInputSource InputSource => InputOverride ?? (InputComponent ? InputComponent as IInteractionInputSource : null);
        public IInteractionDetector Detector => DetectorOverride ?? (DetectorComponent ? DetectorComponent as IInteractionDetector : null);
        public IInteractable Target => hit.Target;
        public InteractionHit Hit => hit;
        public InteractionInput LastInput { get; private set; }
        public InteractionGesture LastGesture { get; private set; }
        public string LastCompletedAction { get; private set; }
        public string LastFailure { get; private set; }
        public CancellationReason LastCancellation { get; private set; }
        public IReadOnlyList<InteractionAction> Actions => actions;
        public GestureResolver PrimaryGesture { get; } = new GestureResolver();
        public GestureResolver SecondaryGesture { get; } = new GestureResolver();
        public InteractionAction PrimaryActive => active[0];
        public InteractionAction SecondaryActive => active[1];
        public bool Locked { get => locked; set { if (locked == value) return; locked = value; if (value) Clear(CancellationReason.Locked); } }
        public event Action<IInteractable, IInteractable> TargetChanged;
        public event Action<FocusPhase, InteractionContext> FocusChanged;
        public event Action<InteractionEvent> Interaction;
        readonly List<InteractionAction> actions = new List<InteractionAction>(16);
        readonly InteractionAction[] active = new InteractionAction[2];
        readonly InteractionContext[] activeContext = new InteractionContext[2];
        InteractionHit hit;
        Action<InteractionGesture> primaryEmit, secondaryEmit;
        double time;
        float delta;
        bool clearing, faulted;

        void Awake() { primaryEmit = g => Resolve(InteractionChannel.Primary, g); secondaryEmit = g => Resolve(InteractionChannel.Secondary, g); }
        void OnEnable() { faulted = false; }
        void Update() { Tick(Time.unscaledTimeAsDouble, Time.unscaledDeltaTime); }
        void OnDisable() { Clear(CancellationReason.Disabled); }
        void OnApplicationFocus(bool focused) { if (!focused) Clear(CancellationReason.InputLost); }
        public void Tick(double now, float deltaTime)
        {
            if (!isActiveAndEnabled) { Clear(CancellationReason.Disabled); return; }
            if (faulted) return;
            if (primaryEmit == null) Awake();
            time = now; delta = Mathf.Max(0, deltaTime);
            try
            {
                if (locked) { Clear(CancellationReason.Locked); return; }
                var input = InputSource; var detector = Detector;
                if (input == null || detector == null || (InputComponent && !InputComponent.isActiveAndEnabled && InputOverride == null)
                    || (DetectorComponent && !DetectorComponent.isActiveAndEnabled && DetectorOverride == null))
                { Clear(CancellationReason.InputLost); return; }
                LastInput = input.ReadInput();
                bool found = detector.Detect(out var next) && Alive(next.Target) && next.Target.IsAvailable;
                if (!found) next = default;
                if (!ReferenceEquals(hit.Target, next.Target))
                {
                    var previous = hit.Target;
                    ClearInternal(next.Target == null ? CancellationReason.TargetLost : CancellationReason.TargetChanged, false);
                    // New presses may acquire a target, but a button already held cannot carry an old gesture across targets.
                    PrimaryGesture.Cancel(LastInput.Primary.Held && !LastInput.Primary.Pressed);
                    SecondaryGesture.Cancel(LastInput.Secondary.Held && !LastInput.Secondary.Pressed);
                    hit = next;
                    if (Alive(Target)) Focus(FocusPhase.Enter);
                    TargetChanged?.Invoke(previous, Target);
                }
                else hit = next;
                if (!Alive(Target) || locked || !isActiveAndEnabled) return;
                actions.Clear(); Target.GetActions(Context(null, InteractionChannel.Primary, InteractionGesture.Press), actions);
                Focus(FocusPhase.Stay);
                if (!Alive(Target) || locked || !isActiveAndEnabled) return;
                CheckActive(0); CheckActive(1);
                PrimaryGesture.Step(LastInput.Primary, now, Options(InteractionChannel.Primary), primaryEmit);
                SecondaryGesture.Step(LastInput.Secondary, now, Options(InteractionChannel.Secondary), secondaryEmit);
                UpdateActive(0); UpdateActive(1);
            }
            catch (Exception exception)
            {
                LastFailure = exception.Message; faulted = true;
                Clear(CancellationReason.Exception);
                Debug.LogException(exception, this);
            }
        }
        public void ResumeAfterFailure() { faulted = false; LastFailure = null; }
        public InteractionContext Context(InteractionAction action, InteractionChannel channel, InteractionGesture gesture)
            => new InteractionContext(this, hit, action, channel, gesture, time, delta);
        public bool GetAvailability(InteractionAction action, out string reason)
        {
            if (!Alive(Target) || !Target.IsAvailable) { reason = "No available target"; return false; }
            if (action == null) { reason = "Missing action"; return false; }
            try { return action.IsAvailable(Context(action, action.Channel, action.Gesture), out reason); }
            catch (Exception exception) { reason = "Condition failed: " + exception.Message; return false; }
        }
        static bool Alive(IInteractable target) => target != null && target.Owner;
        GestureOptions Options(InteractionChannel channel)
        {
            var hold = Select(channel, InteractionGesture.Hold, false);
            return new GestureOptions(Select(channel, InteractionGesture.DoublePress, false) != null, hold != null, DoublePressWindow, hold == null ? .4f : hold.HoldThreshold);
        }
        bool Duplicate(int index)
        {
            for (int j = 0; j < index; j++) if (actions[j] != null && actions[j].Id == actions[index].Id) return true;
            return false;
        }
        InteractionAction Select(InteractionChannel channel, InteractionGesture gesture, bool reportFailure)
        {
            InteractionAction best = null; string failure = null;
            for (int i = 0; i < actions.Count; i++)
            {
                var a = actions[i];
                if (a == null || a.Channel != channel || a.Gesture != gesture || Duplicate(i)) continue;
                if (!a.IsAvailable(Context(a, channel, gesture), out var reason)) { failure = string.IsNullOrEmpty(reason) ? "Action unavailable" : reason; continue; }
                if (best == null || a.Priority > best.Priority) best = a;
            }
            if (best == null && reportFailure && failure != null)
            { LastFailure = failure; Interaction?.Invoke(new InteractionEvent(Context(null, channel, gesture), InteractionPhase.Failed, failure)); }
            return best;
        }
        void Resolve(InteractionChannel channel, InteractionGesture gesture)
        {
            if (!Alive(Target) || !Target.IsAvailable || locked || !isActiveAndEnabled) return;
            LastGesture = gesture;
            int index = (int)channel;
            if (gesture == InteractionGesture.HoldRelease) Finish(index);
            if (!Alive(Target) || locked || !isActiveAndEnabled) return;
            var action = Select(channel, gesture, true);
            if (action == null) return;
            if (active[index] != null) Cancel(index, CancellationReason.Unavailable);
            var context = Context(action, channel, gesture);
            active[index] = action; activeContext[index] = context;
            action.Execute(InteractionPhase.Started, context);
            if (!isActiveAndEnabled || locked) { Clear(locked ? CancellationReason.Locked : CancellationReason.Disabled); return; }
            if (active[index] != action) return;
            Interaction?.Invoke(new InteractionEvent(context, InteractionPhase.Started));
            if (active[index] != action) return;
            if (!Alive(Target) || !Target.IsAvailable) { Cancel(index, CancellationReason.TargetLost); return; }
            if (gesture != InteractionGesture.Hold) Finish(index);
        }
        void CheckActive(int index)
        {
            var action = active[index]; if (action == null) return;
            if (!actions.Contains(action) || !action.IsAvailable(Context(action, action.Channel, action.Gesture), out _, true))
            { Cancel(index, CancellationReason.Unavailable); (index == 0 ? PrimaryGesture : SecondaryGesture).Cancel(); }
        }
        void UpdateActive(int index)
        {
            CheckActive(index);
            var action = active[index]; if (action == null) return;
            if (!Alive(Target) || !Target.IsAvailable) { Clear(CancellationReason.TargetLost); return; }
            var context = Context(action, action.Channel, action.Gesture); activeContext[index] = context;
            action.Execute(InteractionPhase.Updated, context);
            if (active[index] == action) Interaction?.Invoke(new InteractionEvent(context, InteractionPhase.Updated));
        }
        void Finish(int index)
        {
            var action = active[index]; if (action == null) return;
            var context = Context(action, action.Channel, action.Gesture);
            active[index] = null; action.StartCooldown(time);
            action.Execute(InteractionPhase.Completed, context);
            LastCompletedAction = action.Id;
            Interaction?.Invoke(new InteractionEvent(context, InteractionPhase.Executed));
            Interaction?.Invoke(new InteractionEvent(context, InteractionPhase.Completed));
        }
        void Cancel(int index, CancellationReason reason)
        {
            var action = active[index]; if (action == null) return;
            var context = activeContext[index]; active[index] = null; LastCancellation = reason;
            try { action.Execute(InteractionPhase.Cancelled, context, reason); }
            catch (Exception exception) { Debug.LogException(exception, this); }
            try { Interaction?.Invoke(new InteractionEvent(context, InteractionPhase.Cancelled, reason.ToString(), reason)); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
        void Focus(FocusPhase phase)
        {
            var context = Context(null, InteractionChannel.Primary, LastGesture);
            if (Alive(Target)) Target.OnFocus(phase, context);
            FocusChanged?.Invoke(phase, context);
        }
        public void Clear(CancellationReason reason = CancellationReason.InputLost) => ClearInternal(reason, true);
        void ClearInternal(CancellationReason reason, bool notify)
        {
            if (clearing) return;
            clearing = true;
            try
            {
                PrimaryGesture.Cancel(); SecondaryGesture.Cancel();
                Cancel(0, reason); Cancel(1, reason);
                var previous = Target;
                if (previous != null)
                {
                    try { Focus(FocusPhase.Exit); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
                hit = default; actions.Clear();
                if (notify && previous != null)
                {
                    try { TargetChanged?.Invoke(previous, null); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
            }
            finally { hit = default; actions.Clear(); if (notify) LastInput = default; clearing = false; }
        }
    }
}
