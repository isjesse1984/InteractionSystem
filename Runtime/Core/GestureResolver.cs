using System;

namespace Phoretell.InteractionSystem
{
    public enum GestureState { Idle, Down, WaitingForSecond, SecondDown, Holding, Consumed }
    public readonly struct GestureOptions
    {
        public readonly bool HasDouble, HasHold;
        public readonly float DoubleWindow, HoldThreshold;
        public GestureOptions(bool hasDouble, bool hasHold, float doubleWindow, float holdThreshold)
        { HasDouble = hasDouble; HasHold = hasHold; DoubleWindow = InteractionTiming.Safe(doubleWindow, .25f, .01f); HoldThreshold = InteractionTiming.Safe(holdThreshold, .4f, .01f); }
    }
    /// <summary>One semantic button. Feed monotonic unscaled time. Reuse the output callback.</summary>
    public sealed class GestureResolver
    {
        public GestureState State { get; private set; }
        public double DownAt { get; private set; }
        public double DecisionAt { get; private set; }
        GestureOptions options;
        bool suppressUntilRelease;
        public float HoldProgress(double now) => State == GestureState.Holding ? 1 :
            (State == GestureState.Down || State == GestureState.SecondDown) && options.HasHold
            ? UnityEngine.Mathf.Clamp01((float)(now - DownAt) / options.HoldThreshold) : 0;
        public void Cancel(bool suppressHeld = true) { State = GestureState.Idle; DownAt = DecisionAt = 0; suppressUntilRelease = suppressHeld; }
        public void Step(ButtonState input, double now, GestureOptions available, Action<InteractionGesture> emit)
        {
            if (suppressUntilRelease)
            {
                if (!input.Held && !input.Pressed) suppressUntilRelease = false;
                return;
            }
            if (State == GestureState.WaitingForSecond && now > DecisionAt)
            { State = GestureState.Idle; emit(InteractionGesture.Press); }
            if (input.Pressed)
            {
                if (State == GestureState.WaitingForSecond)
                {
                    DownAt = now;
                    State = GestureState.SecondDown;
                    if (!options.HasHold) { State = GestureState.Consumed; emit(InteractionGesture.DoublePress); }
                }
                else if (State == GestureState.Idle)
                {
                    options = available; DownAt = now; State = GestureState.Down;
                    if (!options.HasHold && !options.HasDouble) { State = GestureState.Consumed; emit(InteractionGesture.Press); }
                }
            }
            if ((State == GestureState.Down || State == GestureState.SecondDown) && options.HasHold && input.Held && now - DownAt >= options.HoldThreshold)
            { State = GestureState.Holding; emit(InteractionGesture.Hold); }
            if (input.Released || (!input.Held && !input.Pressed && (State == GestureState.Down || State == GestureState.SecondDown || State == GestureState.Holding || State == GestureState.Consumed)))
            {
                var previous = State;
                State = GestureState.Idle;
                if (previous == GestureState.Holding) emit(InteractionGesture.HoldRelease);
                else if (previous == GestureState.SecondDown) emit(InteractionGesture.DoublePress);
                else if (previous == GestureState.Down)
                {
                    if (options.HasDouble) { State = GestureState.WaitingForSecond; DecisionAt = now + options.DoubleWindow; }
                    else emit(InteractionGesture.Press);
                }
                if (previous != GestureState.Idle && previous != GestureState.WaitingForSecond) emit(InteractionGesture.Release);
            }
        }
    }
}
