using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Phoretell.InteractionSystem.Editor;
namespace Phoretell.InteractionSystem.Tests
{
    public sealed class DetectionAndEditorTests
    {
        GameObject origin, root, child;
        RaycastInteractionDetector detector;
        PhoretellInteractable target;
        const string Folder = "Assets/PhoretellInteractionTestTemp";
        [SetUp] public void Setup()
        {
            origin = new GameObject("Origin"); detector = origin.AddComponent<RaycastInteractionDetector>(); detector.RayOrigin = origin.transform;
            root = new GameObject("Target"); root.transform.position = new Vector3(0, 0, 2); target = root.AddComponent<PhoretellInteractable>();
            child = GameObject.CreatePrimitive(PrimitiveType.Cube); child.transform.SetParent(root.transform, false); Physics.SyncTransforms();
        }
        [TearDown] public void Cleanup() { Object.DestroyImmediate(origin); Object.DestroyImmediate(root); AssetDatabase.DeleteAsset(Folder); }
        [Test] public void ParentLookupAndHitData() { Assert.That(detector.Detect(out var hit), Is.True); Assert.That(hit.Target, Is.SameAs(target)); Assert.That(hit.GameObject, Is.SameAs(child)); Assert.That(hit.Distance, Is.EqualTo(1.5f).Within(.01f)); }
        [Test] public void DirectLookup() { Object.DestroyImmediate(target); var direct = child.AddComponent<PhoretellInteractable>(); Assert.That(detector.Detect(out var hit), Is.True); Assert.That(hit.Target, Is.SameAs(direct)); }
        [Test] public void OutOfRangeIsNotDetected() { detector.Distance = 1; Assert.That(detector.Detect(out _), Is.False); }
        [Test] public void LayerMaskFilters() { detector.Layers = 1 << 5; Assert.That(detector.Detect(out _), Is.False); child.layer = 5; Assert.That(detector.Detect(out _), Is.True); }
        [Test] public void TriggerPolicyFilters() { child.GetComponent<Collider>().isTrigger = true; detector.Triggers = QueryTriggerInteraction.Ignore; Assert.That(detector.Detect(out _), Is.False); detector.Triggers = QueryTriggerInteraction.Collide; Assert.That(detector.Detect(out _), Is.True); }
        [Test] public void MissingOriginReturnsFalse() { detector.RayOrigin = null; Assert.That(detector.Detect(out _), Is.False); }
        [Test] public void ExplicitReferenceOverridesParent() { var reference = child.AddComponent<InteractionTargetReference>(); reference.Target = target; Assert.That(detector.Detect(out var hit), Is.True); Assert.That(hit.Target, Is.SameAs(target)); reference.Target = null; Assert.That(detector.Detect(out _), Is.False); }
        [Test] public void DisabledTargetDoesNotRemainCached() { detector.Detect(out _); target.enabled = false; Assert.That(detector.Detect(out _), Is.False); target.enabled = true; Assert.That(detector.Detect(out _), Is.True); }
        [Test] public void ReparentInvalidatesLookup() { detector.Detect(out _); child.transform.SetParent(origin.transform, true); Assert.That(detector.Detect(out _), Is.False); }
        [Test] public void OccluderBlocksTarget()
        { var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); try { wall.transform.position = new Vector3(0, 0, .7f); wall.transform.localScale = new Vector3(1, 1, .1f); Physics.SyncTransforms(); Assert.That(detector.Detect(out _), Is.False); } finally { Object.DestroyImmediate(wall); } }
        [Test] public void SaturatedRayFailsClosed()
        {
            var objects = new List<GameObject>();
            try
            {
                for (int i = 0; i < 64; i++) { var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.transform.position = new Vector3(0, 0, 1 + i * .01f); obj.transform.localScale = Vector3.one * .1f; objects.Add(obj); }
                Physics.SyncTransforms(); Assert.That(detector.Detect(out _), Is.False); Assert.That(detector.QuerySaturated, Is.True);
            }
            finally { foreach (var obj in objects) Object.DestroyImmediate(obj); }
        }
        [Test] public void SerializedActionEditsUndoRedo()
        {
            target.Actions.Add(new InteractionAction { Id = "before" });
            var serialized = new SerializedObject(target); serialized.FindProperty("Actions").GetArrayElementAtIndex(0).FindPropertyRelative("Id").stringValue = "after"; serialized.ApplyModifiedProperties();
            Undo.FlushUndoRecordObjects(); Assert.That(target.Actions[0].Id, Is.EqualTo("after")); Undo.PerformUndo(); Assert.That(target.Actions[0].Id, Is.EqualTo("before")); Undo.PerformRedo(); Assert.That(target.Actions[0].Id, Is.EqualTo("after"));
        }
        [Test] public void ActionAddRemoveReorderSupportsUndo()
        {
            target.Actions.Add(new InteractionAction { Id = "a" }); target.Actions.Add(new InteractionAction { Id = "b" });
            var serialized = new SerializedObject(target); serialized.FindProperty("Actions").MoveArrayElement(0, 1); serialized.ApplyModifiedProperties(); Undo.FlushUndoRecordObjects();
            Assert.That(target.Actions[0].Id, Is.EqualTo("b")); Undo.PerformUndo(); Assert.That(target.Actions[0].Id, Is.EqualTo("a"));
            Undo.IncrementCurrentGroup(); serialized.Update(); serialized.FindProperty("Actions").InsertArrayElementAtIndex(1); serialized.ApplyModifiedProperties(); Undo.FlushUndoRecordObjects();
            Assert.That(target.Actions.Count, Is.EqualTo(3)); Undo.PerformUndo(); Assert.That(target.Actions.Count, Is.EqualTo(2));
            Undo.IncrementCurrentGroup(); serialized.Update(); serialized.FindProperty("Actions").DeleteArrayElementAtIndex(0); serialized.ApplyModifiedProperties(); Undo.FlushUndoRecordObjects();
            Assert.That(target.Actions.Count, Is.EqualTo(1)); Undo.PerformUndo(); Assert.That(target.Actions.Count, Is.EqualTo(2)); Undo.PerformRedo(); Assert.That(target.Actions.Count, Is.EqualTo(1));
        }
        [Test] public void PrefabRetainsActionsAndConditions()
        {
            AssetDatabase.CreateFolder("Assets", "PhoretellInteractionTestTemp");
            var condition = root.AddComponent<BooleanCondition>(); condition.FailureReason = "Key required";
            var action = new InteractionAction { Id = "saved", Gesture = InteractionGesture.Hold, HoldThreshold = .65f }; action.Conditions.Add(condition); target.Actions.Add(action);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Target.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try { var a = instance.GetComponent<PhoretellInteractable>().Actions[0]; Assert.That(a.Id, Is.EqualTo("saved")); Assert.That(a.HoldThreshold, Is.EqualTo(.65f)); Assert.That(a.Conditions[0], Is.SameAs(instance.GetComponent<BooleanCondition>())); }
            finally { Object.DestroyImmediate(instance); }
        }
        [Test] public void SetupPlayerIsUndoableAndIdempotent()
        {
            var camera = origin.AddComponent<Camera>(); var interactor = InteractionSystemWindow.SetupPlayer(origin, camera);
            var source = interactor.InputComponent; InteractionSystemWindow.SetupPlayer(origin, camera);
            Assert.That(origin.GetComponents<Interactor>().Length, Is.EqualTo(1)); Assert.That(interactor.InputComponent, Is.SameAs(source));
            Undo.PerformUndo(); Undo.PerformUndo(); Assert.That(origin.GetComponent<Interactor>(), Is.Null);
        }
        [Test] public void InvalidConfigurationHasUsefulWarnings()
        {
            target.Actions.Add(new InteractionAction { Id = "", HoldThreshold = -1, Cooldown = -1, Prompt = "" });
            var issues = new List<InteractionIssue>(); InteractionValidation.Validate(target, issues);
            Assert.That(issues.Exists(x => x.Message.Contains("unique ID")), Is.True); Assert.That(issues.Exists(x => x.Message.Contains("Hold threshold")), Is.True); Assert.That(issues.Exists(x => x.Message.Contains("Cooldown")), Is.True);
        }
        [Test] public void SceneSaveReloadPreservesSerializedActions()
        {
            AssetDatabase.CreateFolder("Assets", "PhoretellInteractionTestTemp");
            root.name = "Serialization test target";
            target.Actions.Add(new InteractionAction { Id = "persistent", Channel = InteractionChannel.Secondary, Gesture = InteractionGesture.DoublePress, Cooldown = 2 });
            string path = Folder + "/Scene.unity"; Assert.That(EditorSceneManager.SaveScene(root.scene, path, true), Is.True);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                PhoretellInteractable loadedTarget = null;
                foreach (var obj in scene.GetRootGameObjects()) if (obj.name == root.name) loadedTarget = obj.GetComponent<PhoretellInteractable>();
                Assert.That(loadedTarget, Is.Not.Null); var loaded = loadedTarget.Actions[0];
                Assert.That(loaded.Id, Is.EqualTo("persistent")); Assert.That(loaded.Channel, Is.EqualTo(InteractionChannel.Secondary)); Assert.That(loaded.Cooldown, Is.EqualTo(2));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
        [Test] public void PrefabVariantRetainsActionOverride()
        {
            AssetDatabase.CreateFolder("Assets", "PhoretellInteractionTestTemp"); target.Actions.Add(new InteractionAction { Id = "base", Prompt = "Base prompt" });
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Base.prefab"); var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var so = new SerializedObject(instance.GetComponent<PhoretellInteractable>()); so.FindProperty("Actions").GetArrayElementAtIndex(0).FindPropertyRelative("Prompt").stringValue = "Variant prompt"; so.ApplyModifiedProperties();
                var variant = PrefabUtility.SaveAsPrefabAsset(instance, Folder + "/Variant.prefab");
                Assert.That(PrefabUtility.GetPrefabAssetType(variant), Is.EqualTo(PrefabAssetType.Variant)); Assert.That(variant.GetComponent<PhoretellInteractable>().Actions[0].Prompt, Is.EqualTo("Variant prompt"));
                Assert.That(prefab.GetComponent<PhoretellInteractable>().Actions[0].Prompt, Is.EqualTo("Base prompt"));
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
