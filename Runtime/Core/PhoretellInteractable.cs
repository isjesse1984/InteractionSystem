using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Phoretell.InteractionSystem
{
    [AddComponentMenu("Phoretell/Interaction System/Interactable")]
    [DisallowMultipleComponent]
    public sealed class PhoretellInteractable : MonoBehaviour, IInteractable
    {
        public string TargetName = "";
        public bool InteractionEnabled = true;
        public List<InteractionAction> Actions = new List<InteractionAction>();
        public UnityEvent OnFocusEnter = new UnityEvent(), OnFocusExit = new UnityEvent();
        public event Action<FocusPhase, InteractionContext> FocusChanged;
        public Component Owner => this;
        public bool IsAvailable => this && isActiveAndEnabled && InteractionEnabled;
        public string DisplayName => string.IsNullOrEmpty(TargetName) ? name : TargetName;
        public void GetActions(in InteractionContext context, List<InteractionAction> results)
        { for (int i = 0; i < Actions.Count; i++) if (Actions[i] != null) results.Add(Actions[i]); }
        public void OnFocus(FocusPhase phase, in InteractionContext context)
        {
            if (phase == FocusPhase.Enter) OnFocusEnter.Invoke();
            else if (phase == FocusPhase.Exit) OnFocusExit.Invoke();
            FocusChanged?.Invoke(phase, context);
        }
        void OnEnable() { foreach (var action in Actions) action?.ResetRuntimeState(); }
    }
}
