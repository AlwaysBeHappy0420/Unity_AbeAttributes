using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbeDrawerPriority(60)]
    public sealed class InlineEditorDrawer : AbeAttributeDrawer<InlineEditorAttribute>, IDisposable
    {
        private const string ExpandedKey = "inlineEditor.expanded";

        // Objects whose Inspectors are being drawn right now, from the outside in.
        private static readonly List<UnityEngine.Object> OpenObjects = new List<UnityEngine.Object>();

        private UnityEditor.Editor _editor;

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            InlineEditorAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            // Read before drawing: the field below can change the reference in this event.
            UnityEngine.Object target = property.GetValue() as UnityEngine.Object;
            bool canOpen = target != null && !property.HasMixedValue && !IsOpen(property, target);
            bool expanded = canOpen && property.Context.GetBool(ExpandedKey);

            Rect rect = EditorGUILayout.BeginVertical();

            // Before the field, so that a click on the label opens the foldout.
            if (canOpen)
                DrawFoldout(property, rect, expanded);

            CallNextDrawer(property, label);
            EditorGUILayout.EndVertical();

            if (expanded)
                DrawEditor(property, target);
        }

        private static void DrawFoldout(AbeProperty property, Rect rect, bool expanded)
        {
            // The object field is the last line, headers and messages are above it.
            Rect foldoutRect = new Rect(
                rect.x,
                rect.yMax - EditorGUIUtility.singleLineHeight,
                EditorGUIUtility.labelWidth,
                EditorGUIUtility.singleLineHeight);

            bool newExpanded = AbeEditorGUI.Foldout(foldoutRect, expanded, GUIContent.none);

            if (newExpanded != expanded)
                property.Context.SetBool(ExpandedKey, newExpanded);
        }

        // Two assets can reference each other. Without this check, opening both would never end.
        private static bool IsOpen(AbeProperty property, UnityEngine.Object target)
        {
            return OpenObjects.Contains(target) || Array.IndexOf(property.Tree.Targets, target) >= 0;
        }

        private void DrawEditor(AbeProperty property, UnityEngine.Object target)
        {
            UnityEditor.Editor.CreateCachedEditor(target, null, ref _editor);

            int oldIndent = EditorGUI.indentLevel;
            bool oldHierarchyMode = EditorGUIUtility.hierarchyMode;

            OpenObjects.AddRange(property.Tree.Targets);
            int added = property.Tree.Targets.Length;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space((oldIndent + 1) * AbeEditorGUI.IndentLength);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUI.indentLevel = 0;

            // Draws foldout arrows inside of the box instead of on the margin to the left.
            EditorGUIUtility.hierarchyMode = false;

            try
            {
                _editor.OnInspectorGUI();
            }
            finally
            {
                OpenObjects.RemoveRange(OpenObjects.Count - added, added);
            }

            EditorGUIUtility.hierarchyMode = oldHierarchyMode;
            EditorGUI.indentLevel = oldIndent;
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        public void Dispose()
        {
            if (_editor != null)
                UnityEngine.Object.DestroyImmediate(_editor);

            _editor = null;
        }
    }
}
