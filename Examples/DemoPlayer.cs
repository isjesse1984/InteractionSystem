using UnityEngine;
namespace Phoretell.InteractionSystem.Examples
{
    /// <summary>Dependency-free sample navigation using IMGUI events. Replace with your game's controller.</summary>
    public sealed class DemoPlayer : MonoBehaviour
    {
        public ManualInteractionInput Input;
        public Interactor Interactor;
        bool forward, back, left, right;
        float yaw, pitch;
        void Update()
        {
            var move = new Vector3((right ? 1 : 0) - (left ? 1 : 0), 0, (forward ? 1 : 0) - (back ? 1 : 0));
            transform.position += Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(move, 1) * (3 * Time.unscaledDeltaTime);
        }
        void OnGUI()
        {
            GUI.Box(new Rect(16, 16, 540, 80), "PHORETELL INTERACTION SYSTEM — DEMO\nWASD: move • Drag right mouse: look • E: primary • Q: inspect\nSingle: toggle • Double: knock • Hold: manual movement");
            var e = Event.current;
            if (e.type == EventType.MouseDrag && e.button == 1)
            { yaw += e.delta.x * .25f; pitch = Mathf.Clamp(pitch + e.delta.y * .25f, -75, 75); transform.rotation = Quaternion.Euler(pitch, yaw, 0); e.Use(); }
            if (e.type == EventType.KeyDown || e.type == EventType.KeyUp)
            {
                bool down = e.type == EventType.KeyDown;
                switch (e.keyCode)
                {
                    case KeyCode.W: forward = down; break; case KeyCode.S: back = down; break;
                    case KeyCode.A: left = down; break; case KeyCode.D: right = down; break;
                    case KeyCode.E: if (Input) Input.SetPrimary(down); break;
                    case KeyCode.Q: if (Input) Input.SetSecondary(down); break;
                }
            }
            if (Interactor && Interactor.Target != null && Interactor.Target.Owner && Interactor.Target.Owner.TryGetComponent<DemoMechanism>(out var mechanism))
                GUI.Box(new Rect(16, 108, 540, 36), mechanism.Status);
        }
        void OnApplicationFocus(bool focused) { if (!focused) ResetInput(); }
        void OnDisable() { ResetInput(); }
        void ResetInput() { forward = back = left = right = false; if (Input) { Input.SetPrimary(false); Input.SetSecondary(false); } }
    }
}
