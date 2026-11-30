using System.IO;
using Phoretell.InteractionSystem.Examples;
using Phoretell.InteractionSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Phoretell.InteractionSystem.Editor
{
    public static class DemoSceneBuilder
    {
        public const string DemoPath = "Assets/Phoretell/InteractionSystem/Examples/InteractionDemo.unity";
        public static void CreateInteractive()
        {
            string path = EditorUtility.SaveFilePanelInProject("Create Interaction System demo", "InteractionDemo", "unity", "Choose a new scene path.");
            if (string.IsNullOrEmpty(path)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Create(path);
        }
        public static void Create(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Interaction Demo";
            var cameraObject = new GameObject("Player — WASD / right drag / E / Q");
            cameraObject.transform.position = new Vector3(0, 1.6f, -2.6f);
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>(); camera.backgroundColor = new Color(.06f, .08f, .12f); camera.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.AddComponent<AudioListener>();
            var input = cameraObject.AddComponent<ManualInteractionInput>(); input.PrimaryLabel = "E"; input.SecondaryLabel = "Q";
            var detector = cameraObject.AddComponent<RaycastInteractionDetector>(); detector.View = camera; detector.Distance = 4;
            var interactor = cameraObject.AddComponent<Interactor>(); interactor.View = camera; interactor.InputComponent = input; interactor.DetectorComponent = detector;
            var controller = cameraObject.AddComponent<DemoPlayer>(); controller.Input = input; controller.Interactor = interactor;
            cameraObject.AddComponent<InteractionPrompt>().Interactor = interactor;
            var light = new GameObject("Key Light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(45, -25, 0);
            RenderSettings.ambientLight = new Color(.5f, .55f, .65f);
            var floor = Cube("Floor", new Vector3(0, -.15f, 2), new Vector3(14, .2f, 12));
            floor.GetComponent<Renderer>().sharedMaterial = Material("Floor", new Color(.12f, .16f, .22f));
            var door = Mechanism("01 • Door — tap / double / hold", new Vector3(-.65f, 0, 1), DemoMechanismKind.Door, new Vector3(1.3f, 2.5f, .18f));
            var leaf = door.MovingPart;
            var hinge = new GameObject("Hinge").transform; hinge.SetParent(door.transform, false);
            leaf.SetParent(hinge, false); leaf.localPosition = new Vector3(.65f, 1.25f, 0); door.MovingPart = hinge;
            Add(door, "door.toggle", "Open / Close", InteractionGesture.Press);
            Add(door, "door.knock", "Knock", InteractionGesture.DoublePress, cooldown: .5f);
            Add(door, "door.manual", "Move door", InteractionGesture.Hold);
            Add(door, "door.stop", "Stop movement", InteractionGesture.Release);
            Add(door, "door.inspect", "Inspect", InteractionGesture.Press, InteractionChannel.Secondary);
            var pickup = Mechanism("02 • Pickup — tap / hold inspect", new Vector3(-2.5f, .8f, 1), DemoMechanismKind.Pickup, new Vector3(.45f, .45f, .45f));
            Add(pickup, "pickup.take", "Pick up", InteractionGesture.Press); Add(pickup, "pickup.inspect", "Inspect", InteractionGesture.Hold);
            var button = Mechanism("03 • Button — 2 second cooldown", new Vector3(2.5f, 1, 1), DemoMechanismKind.Button, new Vector3(.6f, .6f, .2f));
            Add(button, "button.activate", "Activate", InteractionGesture.Press, cooldown: 2);
            var drawer = Mechanism("04 • Drawer — hold to slide", new Vector3(-2, .8f, 4), DemoMechanismKind.Drawer, new Vector3(1.4f, .5f, 1));
            Add(drawer, "drawer.move", "Slide drawer", InteractionGesture.Hold);
            var locked = Mechanism("05 • Locked terminal", new Vector3(2, 1, 4), DemoMechanismKind.Button, new Vector3(1, 1, .4f));
            var condition = locked.gameObject.AddComponent<BooleanCondition>(); condition.Allowed = false; condition.FailureReason = "Requires keycard — enable Boolean Condition to unlock";
            Add(locked, "terminal.use", "Use terminal", InteractionGesture.Press).Conditions.Add(condition);
            Add(locked, "terminal.inspect", "Inspect terminal", InteractionGesture.Press, InteractionChannel.Secondary);
            foreach (var mechanism in Object.FindObjectsByType<DemoMechanism>(FindObjectsSortMode.None))
            {
                var sign = new GameObject("Label"); sign.transform.position = mechanism.transform.position + new Vector3(mechanism.Kind == DemoMechanismKind.Door ? .65f : 0, mechanism.Kind == DemoMechanismKind.Door ? 2.75f : .7f, -.15f);
                var text = sign.AddComponent<TextMesh>(); text.text = mechanism.name.Contains("Locked") ? "LOCKED TERMINAL" : mechanism.Kind.ToString().ToUpperInvariant(); text.characterSize = .035f; text.fontSize = 36; text.anchor = TextAnchor.MiddleCenter; text.color = Color.white;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                sign.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorSceneManager.SaveScene(scene, path); AssetDatabase.SaveAssets();
        }
        static GameObject Cube(string name, Vector3 position, Vector3 scale)
        { var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name; obj.transform.position = position; obj.transform.localScale = scale; return obj; }
        static DemoMechanism Mechanism(string name, Vector3 position, DemoMechanismKind kind, Vector3 scale)
        {
            var root = new GameObject(name); root.transform.position = position;
            var part = Cube("Moving part", position, scale); part.transform.SetParent(root.transform, true);
            var mechanism = root.AddComponent<DemoMechanism>(); mechanism.Kind = kind; mechanism.MovingPart = part.transform;
            Color color = kind == DemoMechanismKind.Door ? new Color(.24f, .63f, .69f) : kind == DemoMechanismKind.Pickup ? new Color(.95f, .7f, .25f) : kind == DemoMechanismKind.Drawer ? new Color(.48f, .5f, .8f) : new Color(.3f, .8f, .5f);
            part.GetComponent<Renderer>().sharedMaterial = Material(kind.ToString(), color);
            root.AddComponent<PhoretellInteractable>().TargetName = name.Contains("Locked") ? "Locked terminal" : kind.ToString();
            return mechanism;
        }
        static Material Material(string name, Color color)
        {
            const string folder = "Assets/Phoretell/InteractionSystem/Examples/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Phoretell/InteractionSystem/Examples", "Materials");
            string path = folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Phoretell/Interaction System/Demo Surface")); material.color = color;
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
        static InteractionAction Add(DemoMechanism mechanism, string id, string display, InteractionGesture gesture, InteractionChannel channel = InteractionChannel.Primary, float cooldown = 0)
        {
            var action = new InteractionAction { Id = id, DisplayName = display, Prompt = display, Gesture = gesture, Channel = channel, Executor = mechanism, Cooldown = cooldown };
            mechanism.GetComponent<PhoretellInteractable>().Actions.Add(action); return action;
        }
    }
}
