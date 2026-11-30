#if PHORETELL_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
namespace Phoretell.InteractionSystem.InputSystemIntegration
{
    [AddComponentMenu("Phoretell/Interaction System/Input System Input")]
    public sealed class InputSystemInteractionInput : MonoBehaviour, IInteractionInputSource
    {
        [Tooltip("Use a Button action without Tap/Hold interactions. Gesture timing belongs to the resolver.")]
        public InputActionReference Primary;
        public InputActionReference Secondary;
        public bool EnableAssignedActions = true;
        InputAction primary, secondary;
        sealed class Lease { public int Count; public bool EnabledHere; }
        static readonly Dictionary<InputAction, Lease> leases = new Dictionary<InputAction, Lease>();
        bool ownsPrimary, ownsSecondary, fallbackPrimary, fallbackSecondary;
        static bool Acquire(InputAction action, bool enable)
        {
            if (!enable) return false;
            if (!leases.TryGetValue(action, out var lease)) { lease = new Lease { EnabledHere = !action.enabled }; leases.Add(action, lease); }
            lease.Count++; if (lease.EnabledHere) action.Enable(); return true;
        }
        static void Release(InputAction action, bool owned)
        {
            if (!owned || action == null || !leases.TryGetValue(action, out var lease)) return;
            if (--lease.Count > 0) return;
            if (lease.EnabledHere) action.Disable(); leases.Remove(action);
        }
        void OnEnable()
        {
            fallbackPrimary = !Primary; fallbackSecondary = !Secondary;
            primary = Primary ? Primary.action : new InputAction("Primary", InputActionType.Button, "<Keyboard>/e");
            secondary = Secondary ? Secondary.action : new InputAction("Secondary", InputActionType.Button, "<Keyboard>/q");
            ownsPrimary = Acquire(primary, EnableAssignedActions || fallbackPrimary);
            ownsSecondary = Acquire(secondary, EnableAssignedActions || fallbackSecondary);
        }
        void OnDisable()
        {
            Release(primary, ownsPrimary); Release(secondary, ownsSecondary);
            if (fallbackPrimary) primary?.Dispose(); if (fallbackSecondary) secondary?.Dispose();
            primary = secondary = null;
        }
        static ButtonState Read(InputAction action) => action == null ? default : new ButtonState(action.WasPressedThisFrame(), action.IsPressed(), action.WasReleasedThisFrame());
        public InteractionInput ReadInput() => new InteractionInput(Read(primary), Read(secondary));
        public string GetBindingLabel(InteractionChannel channel)
        {
            var action = channel == InteractionChannel.Primary ? primary : secondary;
            return action == null ? (channel == InteractionChannel.Primary ? "E" : "Q") : action.GetBindingDisplayString();
        }
    }
}
#endif
