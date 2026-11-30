using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Phoretell.InteractionSystem
{
    [Serializable]
    public sealed class InteractionAction
    {
        [Tooltip("Stable ID, unique within this interactable. Duplicate IDs after the first are ignored.")]
        public string Id = "action";
        public string DisplayName = "Interact";
        [Tooltip("Player-facing text displayed by prompt presenters.")]
        public string Prompt = "Interact";
        public InteractionChannel Channel;
        public InteractionGesture Gesture;
        public bool Enabled = true;
        [Tooltip("Keep this action visible with its failure reason when its conditions or cooldown block it.")]
        public bool ShowWhenUnavailable = true;
        [Tooltip("Highest available priority wins. Equal priorities use list order.")]
        public int Priority;
        [Min(.01f), Tooltip("Unscaled seconds before Hold begins. The winning hold action supplies the threshold.")] public float HoldThreshold = .4f;
        [Min(0), Tooltip("Unscaled seconds after completion before this action can begin again.")] public float Cooldown;
        [Tooltip("Components implementing IInteractionCondition. All conditions must pass.")]
        public List<MonoBehaviour> Conditions = new List<MonoBehaviour>();
        [Tooltip("Optional component implementing IInteractionExecutor.")]
        public MonoBehaviour Executor;
        public UnityEvent OnBegin = new UnityEvent();
        public UnityEvent OnUpdate = new UnityEvent();
        public UnityEvent OnComplete = new UnityEvent();
        public UnityEvent OnCancel = new UnityEvent();
        [NonSerialized] public IInteractionExecutor CustomExecutor;
        [NonSerialized] public IInteractionCondition CustomCondition;
        [NonSerialized] double readyAt;
        [NonSerialized] bool cooling;
        public bool IsCoolingDown(double now) => cooling && now < readyAt;
        public void StartCooldown(double now) { cooling = true; readyAt = now + InteractionTiming.Safe(Cooldown, 0); }
        public void ResetRuntimeState() { cooling = false; readyAt = 0; }
        public bool IsAvailable(in InteractionContext context, out string reason, bool ignoreCooldown = false)
        {
            if (!Enabled) { reason = "Action disabled"; return false; }
            if (string.IsNullOrWhiteSpace(Id)) { reason = "Action ID is missing"; return false; }
            if (!ignoreCooldown && IsCoolingDown(context.Time)) { reason = "Cooling down"; return false; }
            if (CustomCondition != null && !CustomCondition.Evaluate(context, out reason)) return false;
            if (Conditions != null) for (int i = 0; i < Conditions.Count; i++)
            {
                var component = Conditions[i];
                if (!component || !(component is IInteractionCondition condition)) { reason = "Condition is missing or invalid"; return false; }
                if (!condition.Evaluate(context, out reason)) return false;
            }
            if (Executor && !(Executor is IInteractionExecutor)) { reason = "Executor must implement IInteractionExecutor"; return false; }
            reason = null; return true;
        }
        public void Execute(InteractionPhase phase, in InteractionContext context, CancellationReason reason = CancellationReason.None)
        {
            var executor = CustomExecutor ?? (Executor ? Executor as IInteractionExecutor : null);
            switch (phase)
            {
                case InteractionPhase.Started: executor?.Begin(context); OnBegin?.Invoke(); break;
                case InteractionPhase.Updated: executor?.Tick(context); OnUpdate?.Invoke(); break;
                case InteractionPhase.Completed: executor?.Complete(context); OnComplete?.Invoke(); break;
                case InteractionPhase.Cancelled: executor?.Cancel(context, reason); OnCancel?.Invoke(); break;
            }
        }
    }
}
