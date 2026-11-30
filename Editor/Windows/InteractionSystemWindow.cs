using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Phoretell.InteractionSystem.Editor
{
    public sealed class InteractionSystemWindow : EditorWindow
    {
        static readonly string[] Tabs = { "OVERVIEW", "SETUP", "INTERACTABLES", "DEBUGGER", "SETTINGS" };
        [SerializeField] int tab;
        [SerializeField] GameObject player;
        [SerializeField] Camera view;
        [SerializeField] Interactor watched;
        [SerializeField] string search = "";
        [SerializeField] float setupRange = 3, setupDoubleWindow = .25f;
        Vector2 scroll;
        GUIStyle header, status;
        bool stylesUseProSkin;
        Interactor[] interactors = Array.Empty<Interactor>();
        PhoretellInteractable[] interactables = Array.Empty<PhoretellInteractable>();
        readonly List<InteractionIssue> issues = new List<InteractionIssue>();
        string notice;
        bool stale = true;
        double refreshAt;
        bool EditingBlocked => EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
        [MenuItem("Tools/Phoretell/Interaction System", false, 101)]
        public static void Open() { var w = GetWindow<InteractionSystemWindow>(); w.titleContent = new GUIContent("Interaction System"); w.minSize = new Vector2(600, 480); w.Show(); }
        void OnEnable() { titleContent = new GUIContent("Interaction System"); minSize = new Vector2(600, 480); EditorApplication.hierarchyChanged += Invalidate; Undo.undoRedoPerformed += Invalidate; Selection.selectionChanged += Repaint; stale = true; }
        void OnDisable() { EditorApplication.hierarchyChanged -= Invalidate; Undo.undoRedoPerformed -= Invalidate; Selection.selectionChanged -= Repaint; }
        void Invalidate() { stale = true; Repaint(); }
        void OnInspectorUpdate() { if (EditorApplication.timeSinceStartup > refreshAt) { stale = true; refreshAt = EditorApplication.timeSinceStartup + 1; } Repaint(); }
        void Refresh()
        {
            interactors = FindObjectsByType<Interactor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            interactables = FindObjectsByType<PhoretellInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            issues.Clear();
            foreach (var interactor in interactors) InteractionValidation.Validate(interactor, issues);
            foreach (var interactable in interactables) InteractionValidation.Validate(interactable, issues);
            if (!watched && interactors.Length > 0) watched = interactors[0];
            stale = false;
        }
        void OnGUI()
        {
            if (stale) Refresh();
            if (header == null || stylesUseProSkin != EditorGUIUtility.isProSkin)
            {
                stylesUseProSkin = EditorGUIUtility.isProSkin;
                header = new GUIStyle(EditorStyles.boldLabel) { fontSize = 19 };
                status = new GUIStyle(EditorStyles.boldLabel);
            }
            header.normal.textColor = EditorGUIUtility.isProSkin ? new Color(.85f, .85f, .85f) : new Color(.12f, .12f, .12f);
            GUILayout.Space(10);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(10);
                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label("PHORETELL INTERACTION SYSTEM", header, GUILayout.Height(28));
                    GUILayout.Label("Phoretell Development  •  " + InteractionVersion.Current, EditorStyles.miniLabel);
                    GUILayout.Space(10);
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        int warnings = 0; foreach (var issue in issues) if (issue.Severity == IssueSeverity.Warning) warnings++;
                        if (status == null) status = new GUIStyle(EditorStyles.boldLabel);
                        bool good = interactors.Length > 0 && warnings == 0;
                        status.normal.textColor = good ? (EditorGUIUtility.isProSkin ? new Color(.4f, .85f, .5f) : new Color(.12f, .45f, .2f)) : (EditorGUIUtility.isProSkin ? new Color(1, .75f, .35f) : new Color(.55f, .3f, .05f));
                        GUILayout.Label("●  " + (interactors.Length == 0 ? "SETUP REQUIRED" : warnings > 0 ? "REVIEW SETUP" : "CONFIGURED"), status);
                        string sceneName = SceneManager.GetActiveScene().name;
                        GUILayout.Label("Active scene: " + (string.IsNullOrEmpty(sceneName) ? "Untitled" : sceneName) + "  •  Counts include all loaded scenes", EditorStyles.wordWrappedMiniLabel);
                        GUILayout.Label(interactors.Length + " interactors  •  " + interactables.Length + " interactables  •  " + warnings + " warnings");
                    }
                    GUILayout.Space(8);
                    int next = GUILayout.Toolbar(tab, Tabs, GUILayout.Height(28));
                    if (next != tab) { tab = next; scroll = Vector2.zero; }
                    GUILayout.Space(10);
                    if (!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice, MessageType.Info);
                    scroll = EditorGUILayout.BeginScrollView(scroll);
                    switch (tab) { case 0: Overview(); break; case 1: Setup(); break; case 2: Interactables(); break; case 3: Debugger(); break; case 4: Settings(); break; }
                    EditorGUILayout.EndScrollView();
                    GUILayout.Space(8);
                    GUILayout.Label("Phoretell Development  •  Interaction System " + InteractionVersion.Current, EditorStyles.centeredGreyMiniLabel);
                }
                GUILayout.Space(10);
            }
        }
        void Overview()
        {
            Heading("Quick setup");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("SET UP PLAYER", GUILayout.Height(32))) tab = 1;
                using (new EditorGUI.DisabledScope(EditingBlocked)) if (GUILayout.Button("CREATE INTERACTABLE", GUILayout.Height(32))) CreateInteractable();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("VALIDATE SCENE", GUILayout.Height(28))) { Refresh(); notice = "Validation refreshed for all loaded scenes."; }
                if (GUILayout.Button("OPEN DEBUGGER", GUILayout.Height(28))) tab = 3;
            }
            Heading("Input integration");
            if (interactors.Length == 0) EditorGUILayout.HelpBox("Start in Setup: choose your player and camera, then add an interactor.", MessageType.Info);
            foreach (var interactor in interactors) EditorGUILayout.ObjectField(interactor.InputComponent ? interactor.InputComponent.GetType().Name : "Missing input source", interactor, typeof(Interactor), true);
            Heading("Interaction setup");
            if (issues.Count == 0 && interactors.Length > 0) EditorGUILayout.HelpBox("GOOD — No configuration issues found. Test interactions in Play Mode.", MessageType.Info);
            if (interactors.Length == 0) GUILayout.Label("Configure a player to validate its input and detection settings.", EditorStyles.wordWrappedMiniLabel);
            foreach (var issue in issues)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label(issue.Severity.ToString().ToUpperInvariant(), EditorStyles.boldLabel);
                    GUILayout.Label(issue.Message, EditorStyles.wordWrappedLabel);
                    if (issue.Object && GUILayout.Button("Select " + issue.Object.name)) Select(issue.Object);
                }
            }
        }
        void Setup()
        {
            Heading("1. Set up your player");
            EditorGUILayout.HelpBox("Choose a scene object and its camera. Setup adds missing components and preserves existing assignments. All changes support Undo.", MessageType.Info);
            player = (GameObject)EditorGUILayout.ObjectField("Player", player, typeof(GameObject), true);
            view = (Camera)EditorGUILayout.ObjectField("Camera", view, typeof(Camera), true);
            if (player && view && player.scene != view.gameObject.scene) EditorGUILayout.HelpBox("Choose a player and camera from the same loaded scene so their references can be saved together.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(EditingBlocked || !player || EditorUtility.IsPersistent(player) || !player.scene.IsValid() || !view || EditorUtility.IsPersistent(view) || view.gameObject.scene != player.scene))
                if (GUILayout.Button("SET UP PLAYER", GUILayout.Height(32)))
                {
                    SetupPlayer(player, view, setupRange, setupDoubleWindow); notice = "Player configured. Add actions to an object with a collider, then enter Play Mode."; Invalidate();
                }
            Heading("2. Create an interactable");
            GUILayout.Label("Select a scene object with a collider, or create a new cube. Add actions in its Inspector.", EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(EditingBlocked))
                if (GUILayout.Button("CREATE INTERACTABLE", GUILayout.Height(28))) CreateInteractable();
            using (new EditorGUI.DisabledScope(EditingBlocked || !player || !player.GetComponent<Interactor>() || EditorUtility.IsPersistent(player)))
                if (GUILayout.Button(new GUIContent("Add prompt UI to player", "Adds the optional IMGUI prompt and connects this player's interactor."), GUILayout.Height(28)))
                {
                    var prompt = player.GetComponent<Phoretell.InteractionSystem.UI.InteractionPrompt>();
                    if (!prompt) prompt = Undo.AddComponent<Phoretell.InteractionSystem.UI.InteractionPrompt>(player);
                    Undo.RecordObject(prompt, "Configure interaction prompt"); prompt.Interactor = player.GetComponent<Interactor>();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(prompt); EditorSceneManager.MarkSceneDirty(player.scene);
                }
            Heading("3. Try the examples");
            GUILayout.Label("Create the sample scene with a door, pickup, cooldown button, drawer, and locked terminal. The sample uses E/Q with WASD navigation and right-mouse drag to look.", EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(EditingBlocked))
                if (GUILayout.Button("Create demo scene…", GUILayout.Height(28))) DemoSceneBuilder.CreateInteractive();
            if (GUILayout.Button("Open User Guide")) OpenGuide();
        }
        public static Interactor SetupPlayer(GameObject obj, Camera camera, float distance = 3, float doubleWindow = .25f)
        {
            if (!obj || !camera || EditorUtility.IsPersistent(obj) || EditorUtility.IsPersistent(camera) || !obj.scene.IsValid() || obj.scene != camera.gameObject.scene)
                throw new ArgumentException("Choose a player and camera from the same loaded scene.");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Set up interaction player");
            var interactor = obj.GetComponent<Interactor>(); if (!interactor) interactor = Undo.AddComponent<Interactor>(obj);
            Undo.RecordObject(interactor, "Configure interactor");
            if (!interactor.InputComponent)
            {
                MonoBehaviour input = null;
                foreach (var component in obj.GetComponents<MonoBehaviour>()) if (component is IInteractionInputSource) { input = component; break; }
                if (!input)
                {
#if ENABLE_LEGACY_INPUT_MANAGER
                    input = Undo.AddComponent<LegacyInteractionInput>(obj);
#else
                    foreach (var type in TypeCache.GetTypesDerivedFrom<MonoBehaviour>())
                        if (type.FullName == "Phoretell.InteractionSystem.InputSystemIntegration.InputSystemInteractionInput") { input = (MonoBehaviour)Undo.AddComponent(obj, type); break; }
                    if (!input) input = Undo.AddComponent<ManualInteractionInput>(obj);
#endif
                }
                interactor.InputComponent = input;
            }
            if (!interactor.DetectorComponent)
            {
                var detector = obj.GetComponent<RaycastInteractionDetector>(); if (!detector) detector = Undo.AddComponent<RaycastInteractionDetector>(obj);
                Undo.RecordObject(detector, "Configure detector"); detector.View = camera; detector.Distance = InteractionTiming.Safe(distance, 3, .01f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(detector); interactor.DetectorComponent = detector;
            }
            interactor.View = camera; interactor.DoublePressWindow = InteractionTiming.Safe(doubleWindow, .25f, .01f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(interactor);
            EditorSceneManager.MarkSceneDirty(obj.scene); Undo.CollapseUndoOperations(group); return interactor;
        }
        void CreateInteractable()
        {
            var obj = Selection.activeGameObject;
            if (!obj || EditorUtility.IsPersistent(obj) || !obj.scene.IsValid())
            { obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = "Interactable"; Undo.RegisterCreatedObjectUndo(obj, "Create interactable"); }
            if (!obj.GetComponent<PhoretellInteractable>()) Undo.AddComponent<PhoretellInteractable>(obj);
            Selection.activeGameObject = obj; EditorSceneManager.MarkSceneDirty(obj.scene); notice = "Add an action in the Inspector. Detection requires a collider on this object or a child."; Invalidate();
        }
        void Interactables()
        {
            search = EditorGUILayout.TextField(new GUIContent("Search", "Filter interactables by object name."), search);
            if (interactables.Length == 0) EditorGUILayout.HelpBox("No interactables in the loaded scenes. Create one from Setup.", MessageType.Info);
            int shown = 0;
            foreach (var target in interactables)
            {
                if (!target || target.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue; shown++;
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                { GUILayout.Label(target.DisplayName + "  •  " + target.Actions.Count + " actions", EditorStyles.wordWrappedLabel); if (GUILayout.Button("Select / Edit", GUILayout.Width(100))) Select(target); }
            }
            if (interactables.Length > 0 && shown == 0) EditorGUILayout.HelpBox("No interactables match your search.", MessageType.Info);
        }
        void Debugger()
        {
            watched = (Interactor)EditorGUILayout.ObjectField("Interactor", watched, typeof(Interactor), true);
            if (!Application.isPlaying) EditorGUILayout.HelpBox("Enter Play Mode and select an interactor to inspect live input, focus, and action timing.", MessageType.Info);
            if (!watched) return;
            if (watched.DetectorComponent is RaycastInteractionDetector detector && detector.QuerySaturated) EditorGUILayout.HelpBox("The ray hit buffer is full. Narrow the detection layer mask or reduce overlapping colliders.", MessageType.Warning);
            EditorGUILayout.ObjectField("Current target", watched.Target?.Owner, typeof(Component), true);
            GUILayout.Label("Distance: " + watched.Hit.Distance.ToString("F2") + " m");
            GUILayout.Label("Lock: " + (watched.Locked ? "LOCKED" : "Unlocked"));
            GUILayout.Label("Input: Primary " + watched.LastInput.Primary.Held + " / Secondary " + watched.LastInput.Secondary.Held);
            GestureDebug("Primary", watched.PrimaryGesture); GestureDebug("Secondary", watched.SecondaryGesture);
            GUILayout.Label("Resolved gesture: " + watched.LastGesture);
            GUILayout.Label("Active: " + (watched.PrimaryActive?.Id ?? "—") + " / " + (watched.SecondaryActive?.Id ?? "—"));
            GUILayout.Label("Last completed: " + (watched.LastCompletedAction ?? "—"));
            GUILayout.Label("Last cancellation: " + watched.LastCancellation);
            if (!string.IsNullOrEmpty(watched.LastFailure)) EditorGUILayout.HelpBox(watched.LastFailure, MessageType.Warning);
            Heading("Actions");
            foreach (var action in watched.Actions)
            {
                bool available = watched.GetAvailability(action, out var reason);
                GUILayout.Label(action.DisplayName + " — " + action.Channel + " " + action.Gesture + " — " + (available ? "Available" : reason), EditorStyles.wordWrappedLabel);
            }
        }
        static void GestureDebug(string label, GestureResolver gesture)
        {
            GUILayout.Label(label + ": " + gesture.State + "  •  Hold: " + gesture.HoldProgress(Time.unscaledTimeAsDouble).ToString("P0"));
            if (gesture.State == GestureState.Down || gesture.State == GestureState.SecondDown || gesture.State == GestureState.Holding) GUILayout.Label("Time held: " + Math.Max(0, Time.unscaledTimeAsDouble - gesture.DownAt).ToString("F2") + " s");
            if (gesture.State == GestureState.WaitingForSecond) GUILayout.Label("Double decision remaining: " + Math.Max(0, gesture.DecisionAt - Time.unscaledTimeAsDouble).ToString("F2") + " s");
        }
        void Settings()
        {
            Heading("Setup defaults");
            EditorGUILayout.HelpBox("These values apply when using Set Up Player. Existing interactors keep their own configuration until you run setup for them.", MessageType.Info);
            setupRange = EditorGUILayout.FloatField("Detection distance", setupRange);
            setupDoubleWindow = EditorGUILayout.FloatField("Double-press window", setupDoubleWindow);
            Heading("Timing policy");
            EditorGUILayout.HelpBox("Press waits for release when Hold is available. With Double Press, a tap waits for a second press after release. A second press held to threshold becomes Hold; releasing it early becomes Double Press. Only one winning action runs per gesture.", MessageType.Info);
            if (GUILayout.Button("Open User Guide")) OpenGuide();
        }
        static void OpenGuide() { var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Phoretell/InteractionSystem/Documentation/UserGuide.md"); if (asset) AssetDatabase.OpenAsset(asset); }
        static void Heading(string text) { GUILayout.Space(8); GUILayout.Label(text, EditorStyles.boldLabel); }
        static void Select(UnityEngine.Object obj) { Selection.activeObject = obj; EditorGUIUtility.PingObject(obj); if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected(); }
    }
}
