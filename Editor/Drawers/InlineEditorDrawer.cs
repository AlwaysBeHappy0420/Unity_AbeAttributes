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
            bool expanded = canOpen && IsExpanded(property);

            Rect rect = EditorGUILayout.BeginVertical();

            // Without a margin to the left, or without a label, the arrow needs its own space.
            bool insertArrow =
                canOpen &&
                (!EditorGUIUtility.hierarchyMode || string.IsNullOrEmpty(label.text));

            // Before the field, so that a click on the label opens the foldout.
            if (canOpen)
                DrawFoldout(property, rect, expanded, insertArrow);

            if (insertArrow)
                EditorGUI.indentLevel++;

            CallNextDrawer(property, label);

            if (insertArrow)
                EditorGUI.indentLevel--;

            EditorGUILayout.EndVertical();

            if (expanded)
                DrawEditor(property, target);
        }

        private static void DrawFoldout(AbeProperty property, Rect rect, bool expanded, bool insertArrow)
        {
            // The object field is the last line, headers and messages are above it.
            Rect foldoutRect = new Rect(
                rect.x,
                rect.yMax - EditorGUIUtility.singleLineHeight,
                Mathf.Max(EditorGUIUtility.labelWidth, AbeEditorGUI.IndentLength),
                EditorGUIUtility.singleLineHeight);

            bool newExpanded;

            using (new AbeFoldoutMarginScope(!insertArrow))
                newExpanded = AbeEditorGUI.Foldout(foldoutRect, expanded, GUIContent.none);

            if (newExpanded != expanded)
                SetExpanded(property, newExpanded);
        }

        // On the property if possible, because that state moves along with list elements.
        private static bool IsExpanded(AbeProperty property)
        {
            return property.SerializedProperty?.isExpanded ?? property.Context.GetBool(ExpandedKey);
        }

        private static void SetExpanded(AbeProperty property, bool expanded)
        {
            if (property.SerializedProperty != null)
                property.SerializedProperty.isExpanded = expanded;
            else
                property.Context.SetBool(ExpandedKey, expanded);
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

            OpenObjects.AddRange(property.Tree.Targets);
            int added = property.Tree.Targets.Length;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space((oldIndent + 1) * AbeEditorGUI.IndentLength);
            EditorGUI.indentLevel = 0;

            try
            {
                using (new AbeBoxScope())
                    _editor.OnInspectorGUI();
            }
            finally
            {
                OpenObjects.RemoveRange(OpenObjects.Count - added, added);
            }

            EditorGUI.indentLevel = oldIndent;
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
