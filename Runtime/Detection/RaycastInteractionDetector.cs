using System.Collections.Generic;
using UnityEngine;
namespace Phoretell.InteractionSystem
{
    [AddComponentMenu("Phoretell/Interaction System/Raycast Detector")]
    public sealed class RaycastInteractionDetector : MonoBehaviour, IInteractionDetector, IInteractionTargetResolver
    {
        public Camera View;
        public Transform RayOrigin;
        public Vector3 LocalDirection = Vector3.forward;
        [Min(.01f)] public float Distance = 3;
        public LayerMask Layers = ~0;
        public QueryTriggerInteraction Triggers = QueryTriggerInteraction.Ignore;
        public bool DrawDebug = true;
        public MonoBehaviour TargetResolver;
        public Ray LastRay { get; private set; }
        public InteractionHit LastHit { get; private set; }
        Collider cachedCollider;
        Transform cachedParent;
        IInteractable cachedTarget;
        InteractionTargetReference cachedReference;
        readonly List<MonoBehaviour> components = new List<MonoBehaviour>(8);
        readonly RaycastHit[] hits = new RaycastHit[64];
        public bool QuerySaturated { get; private set; }
        public bool Detect(out InteractionHit hit)
        {
            hit = default; LastHit = default; QuerySaturated = false;
            var origin = RayOrigin ? RayOrigin : View ? View.transform : null;
            if (!origin || LocalDirection.sqrMagnitude < .000001f) return false;
            LastRay = new Ray(origin.position, origin.TransformDirection(LocalDirection.normalized));
            int count = Physics.RaycastNonAlloc(LastRay, hits, InteractionTiming.Safe(Distance, 3, .01f), Layers, Triggers);
            // Fail closed rather than interact through an unreported occluder if the fixed buffer fills.
            if (count == hits.Length) { QuerySaturated = true; return false; }
            if (count == 0) return false;
            var physicsHit = hits[0];
            for (int i = 1; i < count; i++)
                if (hits[i].distance < physicsHit.distance || (hits[i].distance == physicsHit.distance && CompareColliderIds(hits[i].collider, physicsHit.collider) < 0)) physicsHit = hits[i];
            var target = TargetResolver ? (TargetResolver as IInteractionTargetResolver)?.Resolve(physicsHit.collider) : Resolve(physicsHit.collider);
            if (target == null || !target.Owner || !target.IsAvailable) return false;
            hit = new InteractionHit(target, physicsHit.collider.gameObject, physicsHit.point, physicsHit.normal, physicsHit.distance);
            LastHit = hit; return true;
        }
        static int CompareColliderIds(Collider first, Collider second)
        {
#if UNITY_6000_6_OR_NEWER
            return first.GetEntityId().CompareTo(second.GetEntityId());
#else
            return first.GetInstanceID().CompareTo(second.GetInstanceID());
#endif
        }
        public IInteractable Resolve(Collider collider)
        {
            if (!collider) return null;
            if (collider == cachedCollider && collider.transform.parent == cachedParent && cachedTarget != null && cachedTarget.Owner)
            {
                if (cachedReference) return cachedReference.Target as IInteractable;
                if (collider.transform.IsChildOf(cachedTarget.Owner.transform)) return cachedTarget;
            }
            cachedCollider = collider; cachedParent = collider.transform.parent; cachedTarget = null; cachedReference = null;
            for (var t = collider.transform; t; t = t.parent)
            {
                if (t.TryGetComponent<InteractionTargetReference>(out var reference))
                { cachedReference = reference; cachedTarget = reference.Target as IInteractable; return cachedTarget; }
                components.Clear(); t.GetComponents(components);
                for (int i = 0; i < components.Count; i++)
                    if (components[i] is IInteractable target) { cachedTarget = target; return target; }
            }
            return null;
        }
        public void InvalidateCache() { cachedCollider = null; cachedTarget = null; cachedReference = null; }
        void OnDisable() { InvalidateCache(); LastHit = default; }
        void OnDrawGizmosSelected()
        {
            if (!DrawDebug) return;
            var origin = RayOrigin ? RayOrigin : View ? View.transform : null;
            if (!origin) return;
            Gizmos.color = LastHit.Target != null ? Color.green : Color.cyan;
            Gizmos.DrawRay(origin.position, origin.TransformDirection(LocalDirection.normalized) * InteractionTiming.Safe(Distance, 3, .01f));
            if (LastHit.Target != null) Gizmos.DrawWireSphere(LastHit.Point, .06f);
        }
    }
}
