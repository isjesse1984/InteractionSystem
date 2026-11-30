using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Phoretell.InteractionSystem.Editor
{
    [CustomEditor(typeof(PhoretellInteractable))]
    public sealed class InteractableInspector : UnityEditor.Editor
    {
        readonly List<InteractionIssue> issues = new List<InteractionIssue>();
        bool focus;
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            GUILayout.Label("INTERACTABLE", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("TargetName"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("InteractionEnabled"), new GUIContent("Enable interactions"));
            var actions = serializedObject.FindProperty("Actions");
            GUILayout.Label("Actions: " + actions.arraySize, EditorStyles.miniLabel);
            issues.Clear(); InteractionValidation.Validate((PhoretellInteractable)target, issues);
            if (issues.Count == 0) EditorGUILayout.HelpBox("Ready. Actions resolve by priority, then list order.", MessageType.Info);
            else foreach (var issue in issues) EditorGUILayout.HelpBox(issue.Message, issue.Severity == IssueSeverity.Warning ? MessageType.Warning : MessageType.Info);
            if (actions.arraySize == 0) EditorGUILayout.HelpBox("Add an action, choose its gesture, then connect an executor or UnityEvent callback.", MessageType.Info);
            for (int i = 0; i < actions.arraySize; i++)
            {
                var action = actions.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        action.isExpanded = EditorGUILayout.Foldout(action.isExpanded, action.FindPropertyRelative("DisplayName").stringValue, true);
                        EditorGUILayout.PropertyField(action.FindPropertyRelative("Enabled"), GUIContent.none, GUILayout.Width(18));
                    }
                    var channel = action.FindPropertyRelative("Channel"); var gesture = action.FindPropertyRelative("Gesture");
                    GUILayout.Label(channel.enumDisplayNames[channel.enumValueIndex] + " · " + gesture.enumDisplayNames[gesture.enumValueIndex], EditorStyles.miniLabel);
                    if (action.isExpanded)
                    {
                        Field(action, "DisplayName"); Field(action, "Id"); Field(action, "Prompt"); Field(action, "Channel"); Field(action, "Gesture");
                        Field(action, "Priority"); Field(action, "ShowWhenUnavailable");
                        if (gesture.enumValueIndex == (int)InteractionGesture.Hold) Field(action, "HoldThreshold");
                        Field(action, "Cooldown"); Field(action, "Conditions"); Field(action, "Executor");
                        GUILayout.Label("Execution callbacks", EditorStyles.boldLabel);
                        Field(action, "OnBegin");
                        if (gesture.enumValueIndex == (int)InteractionGesture.Hold) Field(action, "OnUpdate");
                        Field(action, "OnComplete"); Field(action, "OnCancel");
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            using (new EditorGUI.DisabledScope(i == 0)) if (GUILayout.Button(new GUIContent("↑", "Move up"), GUILayout.Width(30))) { actions.MoveArrayElement(i, i - 1); break; }
                            using (new EditorGUI.DisabledScope(i == actions.arraySize - 1)) if (GUILayout.Button(new GUIContent("↓", "Move down"), GUILayout.Width(30))) { actions.MoveArrayElement(i, i + 1); break; }
                            if (GUILayout.Button("Duplicate")) { actions.InsertArrayElementAtIndex(i); actions.GetArrayElementAtIndex(i + 1).FindPropertyRelative("Id").stringValue = Guid.NewGuid().ToString("N"); break; }
                            if (GUILayout.Button("Remove") && EditorUtility.DisplayDialog("Remove action?", "Remove this action and its callbacks? You can undo this change.", "Remove", "Keep")) { actions.DeleteArrayElementAtIndex(i); break; }
                        }
                    }
                }
            }
            if (GUILayout.Button("+ ADD ACTION", GUILayout.Height(28)))
            {
                serializedObject.ApplyModifiedProperties(); Undo.RecordObject(target, "Add interaction action");
                ((PhoretellInteractable)target).Actions.Add(new InteractionAction { Id = Guid.NewGuid().ToString("N") });
                PrefabUtility.RecordPrefabInstancePropertyModifications(target); EditorUtility.SetDirty(target); serializedObject.Update();
            }
            focus = EditorGUILayout.Foldout(focus, "Focus events", true);
            if (focus) { EditorGUILayout.PropertyField(serializedObject.FindProperty("OnFocusEnter")); EditorGUILayout.PropertyField(serializedObject.FindProperty("OnFocusExit")); }
            serializedObject.ApplyModifiedProperties();
        }
        static void Field(SerializedProperty parent, string name)
        {
            var property = parent.FindPropertyRelative(name);
            if (name == "ShowWhenUnavailable") EditorGUILayout.PropertyField(property, new GUIContent("Show unavailable", property.tooltip), true);
            else EditorGUILayout.PropertyField(property, true);
        }
    }
    [CustomEditor(typeof(Interactor))]
    public sealed class InteractorInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            GUILayout.Label("INTERACTOR", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Assign semantic input and a detector. Each interactor has independent focus and gesture state.", MessageType.Info);
            DrawDefaultInspector();
            if (GUILayout.Button("Open Interaction System", GUILayout.Height(28))) InteractionSystemWindow.Open();
        }
    }
}
