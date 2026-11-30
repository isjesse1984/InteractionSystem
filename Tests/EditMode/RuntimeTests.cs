using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Phoretell.InteractionSystem.Editor;
namespace Phoretell.InteractionSystem.Tests
{
    public sealed class RuntimeTests
    {
        sealed class Detector : IInteractionDetector { public IInteractable Target; public bool Detect(out InteractionHit hit) { hit = new InteractionHit(Target, Target?.Owner ? Target.Owner.gameObject : null, Vector3.zero, Vector3.forward, 1); return Target != null; } }
        sealed class Input : IInteractionInputSource { public InteractionInput Value; public InteractionInput ReadInput() => Value; public string GetBindingLabel(InteractionChannel c) => "Test"; }
        sealed class Executor : IInteractionExecutor
        { public int Begins, Updates, Completes, Cancels; public void Begin(in InteractionContext c) { Begins++; } public void Tick(in InteractionContext c) { Updates++; } public void Complete(in InteractionContext c) { Completes++; } public void Cancel(in InteractionContext c, CancellationReason r) { Cancels++; } }
        GameObject player, targetObject;
        Interactor interactor;
        PhoretellInteractable target;
        Detector detector;
        Input input;
        Executor executor;
        InteractionAction action;
        [SetUp] public void Setup()
        {
            player = new GameObject("Player"); targetObject = new GameObject("Target"); interactor = player.AddComponent<Interactor>(); target = targetObject.AddComponent<PhoretellInteractable>();
            detector = new Detector { Target = target }; input = new Input(); interactor.InputOverride = input; interactor.DetectorOverride = detector;
            executor = new Executor(); action = new InteractionAction { Id = "test", CustomExecutor = executor }; target.Actions.Add(action); Tick(0);
        }
        [TearDown] public void Cleanup() { Object.DestroyImmediate(player); Object.DestroyImmediate(targetObject); }
        void Tick(double t, bool down = false, bool held = false, bool up = false, bool secondary = false)
        { var b = new ButtonState(down, held, up); input.Value = secondary ? new InteractionInput(default, b) : new InteractionInput(b, default); interactor.Tick(t, .1f); }
        void Hold() { action.Gesture = InteractionGesture.Hold; Tick(.1, true, true); Tick(.6, held: true); }
        [Test] public void AcquiresAndLosesTarget() { Assert.That(interactor.Target, Is.SameAs(target)); detector.Target = null; Tick(.1); Assert.That(interactor.Target, Is.Null); Assert.That(interactor.Actions.Count, Is.Zero); }
        [Test] public void FocusEntersAndExitsOnce() { int enter = 0, exit = 0; interactor.FocusChanged += (p, c) => { if (p == FocusPhase.Enter) enter++; if (p == FocusPhase.Exit) exit++; }; detector.Target = null; Tick(.1); detector.Target = target; Tick(.2); Tick(.3); detector.Target = null; Tick(.4); Assert.That(enter, Is.EqualTo(1)); Assert.That(exit, Is.EqualTo(2)); }
        [Test] public void PressRunsLifecycleOnce() { Tick(.1, true, true); Tick(.2, up: true); Assert.That(executor.Begins, Is.EqualTo(1)); Assert.That(executor.Completes, Is.EqualTo(1)); }
        [Test] public void SecondaryIsIndependent() { action.Channel = InteractionChannel.Secondary; Tick(.1, true, true); Assert.That(executor.Begins, Is.Zero); Tick(.2, true, true, secondary: true); Assert.That(executor.Begins, Is.EqualTo(1)); }
        [Test] public void HoldUpdatesAndCompletes() { Hold(); Tick(.7, held: true); Assert.That(executor.Updates, Is.GreaterThanOrEqualTo(2)); Tick(.8, up: true); Assert.That(executor.Completes, Is.EqualTo(1)); Assert.That(interactor.PrimaryActive, Is.Null); }
        [Test] public void LookAwayCancels() { Hold(); detector.Target = null; Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); Assert.That(interactor.PrimaryActive, Is.Null); }
        [Test] public void DestroyedTargetCancels() { Hold(); Object.DestroyImmediate(targetObject); Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); Assert.That(interactor.Target, Is.Null); }
        [Test] public void DisabledTargetCancels() { Hold(); target.enabled = false; Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); }
        [Test] public void DisabledInteractorCancels() { Hold(); interactor.enabled = false; Tick(.7); Assert.That(executor.Cancels, Is.EqualTo(1)); Assert.That(interactor.Target, Is.Null); }
        [Test] public void DisabledActionCancels() { Hold(); action.Enabled = false; Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); Tick(.8, up: true); Assert.That(executor.Completes, Is.Zero); }
        [Test] public void RemovedActionCancels() { Hold(); target.Actions.Clear(); Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); }
        [Test] public void LockCancelsImmediately() { Hold(); interactor.Locked = true; Assert.That(executor.Cancels, Is.EqualTo(1)); interactor.Locked = false; Tick(.7, held: true); Assert.That(executor.Begins, Is.EqualTo(1)); }
        [Test] public void CooldownBlocksThenExpires() { action.Cooldown = 1; Tick(.1, true, true); Tick(.2, up: true); Tick(.3, true, true); Assert.That(executor.Begins, Is.EqualTo(1)); Tick(.4, up: true); Tick(1.2, true, true); Assert.That(executor.Begins, Is.EqualTo(2)); }
        [Test] public void ConditionReportsFailure() { var condition = targetObject.AddComponent<BooleanCondition>(); condition.Allowed = false; condition.FailureReason = "Requires key"; action.Conditions.Add(condition); Tick(.1, true, true); Assert.That(executor.Begins, Is.Zero); Assert.That(interactor.LastFailure, Is.EqualTo("Requires key")); }
        [Test] public void HigherPriorityWins() { var second = new InteractionAction { Id = "second", Priority = 2, CustomExecutor = new Executor() }; target.Actions.Add(second); Tick(.1, true, true); Assert.That(executor.Begins, Is.Zero); Assert.That(interactor.LastCompletedAction, Is.EqualTo("second")); }
        [Test] public void SamePriorityUsesListOrderAndWarns() { target.Actions.Add(new InteractionAction { Id = "second" }); Tick(.1, true, true); Assert.That(executor.Begins, Is.EqualTo(1)); var issues = new List<InteractionIssue>(); InteractionValidation.Validate(target, issues); Assert.That(issues.Exists(i => i.Message.Contains("Same gesture")), Is.True); }
        [Test] public void DuplicateIdsAreValidatedAndDoNotExecuteTwice() { target.Actions.Add(new InteractionAction { Id = "test", Priority = 100, CustomExecutor = executor }); Tick(.1, true, true); Assert.That(executor.Begins, Is.EqualTo(1)); var issues = new List<InteractionIssue>(); InteractionValidation.Validate(target, issues); Assert.That(issues.Exists(i => i.Message.Contains("Duplicate ID")), Is.True); }
        [Test] public void MissingIdCannotExecute() { action.Id = ""; Tick(.1, true, true); Assert.That(executor.Begins, Is.Zero); }
        [Test] public void CallbackCanDisableInteractorWithoutStaleAction() { action.OnBegin.AddListener(() => interactor.enabled = false); Tick(.1, true, true); Assert.That(interactor.PrimaryActive, Is.Null); Assert.That(executor.Cancels, Is.EqualTo(1)); }
        [Test] public void TargetSwitchDuringHoldCancelsAndDoesNotTransfer() { Hold(); var other = new GameObject("Other"); try { detector.Target = other.AddComponent<PhoretellInteractable>(); Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); Assert.That(interactor.PrimaryActive, Is.Null); } finally { Object.DestroyImmediate(other); } }
        [Test] public void TargetSwitchDiscardsPendingSingle() { target.Actions.Add(new InteractionAction { Id = "double", Gesture = InteractionGesture.DoublePress }); Tick(.1, true, true); Tick(.15, up: true); detector.Target = null; Tick(.2); detector.Target = target; Tick(1); Assert.That(executor.Begins, Is.Zero); }
        [Test] public void MultipleInteractorsKeepSeparateGestureState() { var obj = new GameObject("Other Player"); try { var other = obj.AddComponent<Interactor>(); other.InputOverride = new Input(); other.DetectorOverride = detector; other.Tick(0, .1f); Hold(); Assert.That(other.PrimaryActive, Is.Null); Assert.That(other.Target, Is.SameAs(target)); } finally { Object.DestroyImmediate(obj); } }
        [Test] public void InputLossClearsHoldAndInputState() { Hold(); interactor.InputOverride = null; Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); Assert.That(interactor.LastInput.Primary.Held, Is.False); Assert.That(interactor.Target, Is.Null); }
        [Test] public void ConditionChangingDuringHoldCancels() { var condition = targetObject.AddComponent<BooleanCondition>(); action.Conditions.Add(condition); Hold(); condition.Allowed = false; Tick(.7, held: true); Assert.That(executor.Cancels, Is.EqualTo(1)); }
        [Test] public void HoldDisabledByBeginDoesNotReceiveAnUpdate() { action.OnBegin.AddListener(() => action.Enabled = false); Hold(); Assert.That(executor.Updates, Is.Zero); Assert.That(executor.Cancels, Is.EqualTo(1)); }
        [Test] public void DestroyedInteractorDoesNotLeaveExecutorActive() { Hold(); interactor.Clear(CancellationReason.Disabled); Object.DestroyImmediate(player); Assert.That(executor.Cancels, Is.EqualTo(1)); }
        [Test] public void SteadyStateTicksDoNotAllocateManagedMemory()
        {
            for (int i = 0; i < 100; i++) Tick(i * .01);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Tick(2 + i * .01);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero, "Core idle ticks should reuse their buffers and callbacks.");
        }
    }
}
