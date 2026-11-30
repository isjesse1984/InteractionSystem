using System.Collections.Generic;
using NUnit.Framework;
namespace Phoretell.InteractionSystem.Tests
{
    public sealed class GestureTests
    {
        GestureResolver resolver;
        List<InteractionGesture> events;
        GestureOptions options;
        [SetUp] public void Setup() { resolver = new GestureResolver(); events = new List<InteractionGesture>(); options = new GestureOptions(true, true, .25f, .4f); }
        void Step(double time, bool down = false, bool held = false, bool up = false) => resolver.Step(new ButtonState(down, held, up), time, options, events.Add);
        [Test] public void SingleWaitsForDoubleWindow()
        { Step(0, true, true); Step(.1, up: true); Assert.That(events, Has.No.Member(InteractionGesture.Press)); Step(.34); Assert.That(events, Has.No.Member(InteractionGesture.Press)); Step(.36); Assert.That(events.FindAll(g => g == InteractionGesture.Press).Count, Is.EqualTo(1)); Step(1); Assert.That(events.FindAll(g => g == InteractionGesture.Press).Count, Is.EqualTo(1)); }
        [Test] public void DoubleNeverExecutesSingle()
        { Step(0, true, true); Step(.05, up: true); Step(.15, true, true); Step(.2, up: true); Step(1); Assert.That(events, Has.Member(InteractionGesture.DoublePress)); Assert.That(events, Has.No.Member(InteractionGesture.Press)); }
        [Test] public void HoldNeverExecutesPressBeforeOrAfterRelease()
        { Step(0, true, true); Step(.39, held: true); Assert.That(events, Is.Empty); Step(.41, held: true); Step(.8, held: true); Step(.9, up: true); Step(2); Assert.That(events, Is.EqualTo(new[] { InteractionGesture.Hold, InteractionGesture.HoldRelease, InteractionGesture.Release })); }
        [Test] public void SecondClickHeldBecomesHoldOnly()
        { Step(0, true, true); Step(.05, up: true); Step(.15, true, true); Step(.56, held: true); Step(.7, up: true); Assert.That(events, Has.Member(InteractionGesture.Hold)); Assert.That(events, Has.No.Member(InteractionGesture.DoublePress)); Assert.That(events, Has.No.Member(InteractionGesture.Press)); }
        [Test] public void CancelDiscardsPendingClick()
        { Step(0, true, true); Step(.05, up: true); resolver.Cancel(); Step(1); Assert.That(events, Has.No.Member(InteractionGesture.Press)); }
        [Test] public void CancelHeldRequiresReleaseBeforeNewGesture()
        { Step(0, true, true); resolver.Cancel(); Step(.5, held: true); Step(.6, up: true); Assert.That(events, Is.Empty); Step(1, true, true); Step(1.5, held: true); Assert.That(events, Has.Member(InteractionGesture.Hold)); }
        [Test] public void PressOnlyIsImmediate()
        { options = new GestureOptions(false, false, .25f, .4f); Step(0, true, true); Assert.That(events, Is.EqualTo(new[] { InteractionGesture.Press })); }
        [Test] public void DoubleOnlyCommitsOnSecondDown()
        { options = new GestureOptions(true, false, .25f, .4f); Step(0, true, true); Step(.05, up: true); Step(.1, true, true); Assert.That(events, Has.Member(InteractionGesture.DoublePress)); Assert.That(events, Has.No.Member(InteractionGesture.Press)); }
        [Test] public void EarlyReleaseBecomesPressWhenOnlyHoldCompetes()
        { options = new GestureOptions(false, true, .25f, .4f); Step(0, true, true); Step(.1, up: true); Assert.That(events, Has.Member(InteractionGesture.Press)); Assert.That(events, Has.No.Member(InteractionGesture.Hold)); }
        [TestCase(-1f)] [TestCase(0f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidThresholdsHaveFinitePositiveFallback(float threshold)
        { options = new GestureOptions(true, true, threshold, threshold); Assert.That(options.HoldThreshold, Is.GreaterThan(0)); Assert.That(options.DoubleWindow, Is.GreaterThan(0)); Assert.That(float.IsInfinity(options.HoldThreshold), Is.False); }
        [Test] public void LongThresholdIsBounded() { options = new GestureOptions(true, true, 100000, 100000); Assert.That(options.HoldThreshold, Is.EqualTo(3600)); }
        [Test] public void MissingReleaseEdgeStillEndsHold()
        { Step(0, true, true); Step(.5, held: true); Step(.6); Assert.That(events, Has.Member(InteractionGesture.HoldRelease)); Assert.That(resolver.State, Is.EqualTo(GestureState.Idle)); }
    }
}
