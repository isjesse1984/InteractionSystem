using System.Collections.Generic;
using UnityEngine;
namespace Phoretell.InteractionSystem.Editor
{
    public enum IssueSeverity { Good, Review, Warning }
    public readonly struct InteractionIssue
    {
        public readonly IssueSeverity Severity;
        public readonly string Message;
        public readonly Object Object;
        public InteractionIssue(IssueSeverity severity, string message, Object obj) { Severity = severity; Message = message; Object = obj; }
    }
    public static class InteractionValidation
    {
        public static void Validate(PhoretellInteractable target, List<InteractionIssue> issues)
        {
            if (!target) return;
            if (target.Actions.Count == 0) issues.Add(new InteractionIssue(IssueSeverity.Review, "No actions. Add an action to make this object interactive.", target));
            for (int i = 0; i < target.Actions.Count; i++)
            {
                var a = target.Actions[i]; string prefix = "Action " + (i + 1) + ": ";
                if (a == null) { issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Missing action.", target)); continue; }
                if (string.IsNullOrWhiteSpace(a.Id)) issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Add a unique ID.", target));
                if (string.IsNullOrWhiteSpace(a.Prompt)) issues.Add(new InteractionIssue(IssueSeverity.Review, prefix + "No prompt text.", target));
                if (float.IsNaN(a.HoldThreshold) || float.IsInfinity(a.HoldThreshold) || a.HoldThreshold < .01f || a.HoldThreshold > 3600)
                    issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Hold threshold must be 0.01–3600 seconds.", target));
                if (float.IsNaN(a.Cooldown) || float.IsInfinity(a.Cooldown) || a.Cooldown < 0 || a.Cooldown > 3600)
                    issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Cooldown must be 0–3600 seconds.", target));
                if (a.Executor && !(a.Executor is IInteractionExecutor)) issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Executor must implement IInteractionExecutor.", target));
                if (!a.Executor && a.CustomExecutor == null && a.OnBegin.GetPersistentEventCount() == 0 && a.OnComplete.GetPersistentEventCount() == 0)
                    issues.Add(new InteractionIssue(IssueSeverity.Review, prefix + "Assign an executor or execution callback (unless provided by code).", target));
                if (a.Conditions != null) foreach (var condition in a.Conditions)
                    if (!condition || !(condition is IInteractionCondition)) issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Condition is missing or does not implement IInteractionCondition.", target));
                for (int j = 0; j < i; j++)
                {
                    var other = target.Actions[j]; if (other == null) continue;
                    if (other.Id == a.Id) issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Duplicate ID '" + a.Id + "'. Only the first occurrence can run.", target));
                    if (a.Enabled && other.Enabled && other.Gesture == a.Gesture && other.Channel == a.Channel && other.Priority == a.Priority)
                        issues.Add(new InteractionIssue(IssueSeverity.Warning, prefix + "Same gesture and priority as action " + (j + 1) + ". First available action wins; adjust priority or conditions.", target));
                }
            }
        }
        public static void Validate(Interactor interactor, List<InteractionIssue> issues)
        {
            if (!(interactor.InputComponent is IInteractionInputSource)) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Assign an input source to " + interactor.name + ".", interactor));
            if (!(interactor.DetectorComponent is IInteractionDetector)) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Assign an interaction detector to " + interactor.name + ".", interactor));
            if (interactor.DoublePressWindow < .01f || interactor.DoublePressWindow > 3600 || float.IsNaN(interactor.DoublePressWindow) || float.IsInfinity(interactor.DoublePressWindow))
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "Double-press window must be 0.01–3600 seconds.", interactor));
            if (interactor.DetectorComponent is RaycastInteractionDetector ray)
            {
                if (!ray.View && !ray.RayOrigin) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Assign a camera or ray origin.", ray));
                if (ray.Layers.value == 0) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Detection layer mask is Nothing.", ray));
                if (ray.Distance <= 0 || float.IsNaN(ray.Distance) || float.IsInfinity(ray.Distance)) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Detection distance must be positive and finite.", ray));
                if (ray.LocalDirection.sqrMagnitude < .000001f) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Ray direction cannot be zero.", ray));
                if (ray.TargetResolver && !(ray.TargetResolver is IInteractionTargetResolver)) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Target resolver has the wrong component type.", ray));
            }
#if !ENABLE_LEGACY_INPUT_MANAGER
            if (interactor.InputComponent is LegacyInteractionInput) issues.Add(new InteractionIssue(IssueSeverity.Warning, "Legacy Input is disabled in Player Settings. Use Input System Input or Manual Input.", interactor));
#endif
        }
    }
}
