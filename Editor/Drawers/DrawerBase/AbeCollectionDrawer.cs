
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013 // Property or event is not cleaned up
#pragma warning disable UAL0010 // Class is not cleaned up

#endif
namespace AbeAttributes.Editor
{
    internal sealed class AbeCollectionDrawer : AbeValueDrawer<IEnumerable>
    {
        // ================================================================
        // Layout Settings
        // ================================================================

        private static class Layout
        {
            // Native Collection
            public static float NativeHeaderHeight = EditorGUIUtility.singleLineHeight;
            public const float NativeSizeWidth = 30f;
            public const float NativeSizeSpacing = 4f;
            public const float NativeSizeRightInset = 5f;
            public const float NativeHeaderLeftPadding = 10f;

            // Native Element
            public const float NativeElementIndent = 1f;

            // Native Buttons
            public const float NativeButtonWidth = 24f;

            // Background
            public const float BackgroundMinFactor = 0.25f;
            public const float BackgroundFactor = 0.5f;
        }

        private readonly AbeSerializedListView _serializedList = new AbeSerializedListView();

        // ================================================================
        // Entry
        // ================================================================

        protected override void DrawValuePropertyLayout(AbeProperty property, GUIContent label)
        {
            if (property == null)
                return;

            Type valueType = property.ValueEntry.ValueType;
            SerializedProperty sp = property.SerializedProperty;

            // Not serialized, so there is nothing to edit. Still useful with ShowInInspector.
            if (sp == null && typeof(IDictionary).IsAssignableFrom(valueType))
            {
                DrawReadOnlyDictionary(property, label);
                return;
            }

            // Unity 6.6+ handles Dictionary serialization and Inspector drawing.
            // Do not route dictionaries through Abe's native collection drawer.
#if UNITY_6000_7_OR_NEWER
            if (IsDictionaryType(valueType))
            {
                DrawSerializedDictionary(sp, label);
                return;
            }
#endif

            if (!AbeCollectionUtility.IsCollectionType(valueType))
            {
                CallNextDrawer(property, label);
                return;
            }

            if (AbeCollectionUtility.IsSerializedCollection(sp))
            {
                DrawSerializedCollection(property, sp, label);
                return;
            }

            DrawNativeCollection(property, label);
        }

        // ================================================================
        // Unity Dictionary
        // ================================================================

        private static bool IsDictionaryType(Type type)
        {
            return type != null &&
                   type.IsGenericType &&
                   type.GetGenericTypeDefinition() == typeof(Dictionary<,>);
        }

        private static void DrawSerializedDictionary(SerializedProperty sp, GUIContent label)
        {
            float height = EditorGUI.GetPropertyHeight(sp, label, true);
            Rect rect = EditorGUILayout.GetControlRect(false, height);

            // Let Unity draw and manage the dictionary's native Key/Value UI.
            EditorGUI.PropertyField(rect, sp, label, true);
        }

        private static void DrawReadOnlyDictionary(AbeProperty property, GUIContent label)
        {
            AbeEditorGUI.DrawDecorators(property);

            if (!(property.GetValue() is IDictionary dictionary))
            {
                EditorGUILayout.LabelField(label, new GUIContent(property.ValueEntry.ReadError ?? "null"));
                return;
            }

            bool expanded = property.Context.GetBool("dictionary.expanded");
            GUIContent header = new GUIContent(label.text + " (" + dictionary.Count + ")", label.tooltip);
            bool newExpanded = AbeEditorGUI.Foldout(EditorGUILayout.GetControlRect(), expanded, header);

            if (newExpanded != expanded)
                property.Context.SetBool("dictionary.expanded", newExpanded);

            if (!expanded)
                return;

            EditorGUI.indentLevel++;

            foreach (DictionaryEntry entry in dictionary)
                EditorGUILayout.LabelField(entry.Key.ToString(), entry.Value?.ToString() ?? "null");

            EditorGUI.indentLevel--;
        }

        // ================================================================
        // Serialized Collection
        // Unity Native Property Drawer
        // ================================================================

        private void DrawSerializedCollection(AbeProperty property, SerializedProperty sp, GUIContent label)
        {
            // Unity's list does not know Abe, so attributes on or inside the elements would
            // be ignored. Use it only when there are none.
            if (property.DrawsAbeChildren)
            {
                _serializedList.Draw(property, label);
                return;
            }

            int oldSize = sp.arraySize;

            // Use Unity's own collection layout.
            float height = EditorGUI.GetPropertyHeight(sp, label, true);
            Rect rect = EditorGUILayout.GetControlRect(false, height);

            // Multi-object drag drop on collection header.
            Rect headerRect = new(
                rect.x,
                rect.y,
                rect.width,
                EditorGUIUtility.singleLineHeight);

            HandleMultiObjectDrop(property, sp, headerRect);

            EditorGUI.PropertyField(rect, sp, label, true);

            if (sp.arraySize != oldSize)
                property.ClearChildren();
        }

        // ================================================================
        // Multi Object Drop
        // ================================================================

        internal static void HandleMultiObjectDrop(AbeProperty property, SerializedProperty sp, Rect dropRect)
        {
            Event e = Event.current;

            if (!dropRect.Contains(e.mousePosition))
                return;

            if (e.type != EventType.DragUpdated &&
                e.type != EventType.DragPerform)
                return;

            Type elementType = AbeCollectionUtility.GetElementType(property.ValueEntry.ValueType);

            if (elementType == null ||
                !typeof(UnityEngine.Object).IsAssignableFrom(elementType))
                return;

            UnityEngine.Object[] draggedObjects = DragAndDrop.objectReferences;

            if (draggedObjects == null || draggedObjects.Length == 0)
                return;

            int validCount = CountValidDraggedObjects(draggedObjects, elementType);

            if (validCount <= 0)
                return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

            if (e.type != EventType.DragPerform)
            {
                e.Use();
                return;
            }

            DragAndDrop.AcceptDrag();
            e.Use();

            property.Tree.Defer(() => AddDraggedObjects(property, sp, draggedObjects, elementType, validCount));
        }

        private static void AddDraggedObjects(
            AbeProperty property,
            SerializedProperty sp,
            UnityEngine.Object[] draggedObjects,
            Type elementType,
            int validCount)
        {
            int elementIndex = sp.arraySize;
            sp.arraySize += validCount;

            for (int i = 0; i < draggedObjects.Length; i++)
            {
                if (!IsValidDraggedObject(draggedObjects[i], elementType))
                    continue;

                sp.GetArrayElementAtIndex(elementIndex).objectReferenceValue = draggedObjects[i];
                elementIndex++;
            }

            property.Tree.NotifyChanged(property, false);
        }

        private static int CountValidDraggedObjects(UnityEngine.Object[] draggedObjects, Type elementType)
        {
            int count = 0;

            for (int i = 0; i < draggedObjects.Length; i++)
            {
                if (IsValidDraggedObject(draggedObjects[i], elementType))
                    count++;
            }

            return count;
        }

        private static bool IsValidDraggedObject(UnityEngine.Object draggedObject, Type elementType)
        {
            return draggedObject != null &&
                   elementType.IsAssignableFrom(draggedObject.GetType());
        }

        // ================================================================
        // Native Collection
        // ================================================================

        private void DrawNativeCollection(AbeProperty property, GUIContent label)
        {
            AbeEditorGUI.DrawDecorators(property);

            int listDepth = GetListDepth(property);

            using (new EditorGUI.DisabledScope(!property.State.Enabled))
            {
                BeginCollectionBox(listDepth);

                // ---------- Header ----------

                Rect headerRect = EditorGUI.IndentedRect(
                    EditorGUILayout.GetControlRect(true, Layout.NativeHeaderHeight));

                int oldIndent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = 0;

                Rect sizeRect = new(
                    headerRect.xMax - Layout.NativeSizeWidth - Layout.NativeSizeRightInset,
                    headerRect.y,
                    Layout.NativeSizeWidth,
                    headerRect.height);

                float foldoutX = headerRect.x + Layout.NativeHeaderLeftPadding;

                Rect foldoutRect = new(
                    foldoutX,
                    headerRect.y,
                    Mathf.Max(0f, sizeRect.x - Layout.NativeSizeSpacing - foldoutX),
                    headerRect.height);

                SavedBool expandedState = property.Context.GetSavedBool(
                    "nativeCollection.expanded",
                    false);

                bool expanded = expandedState.value;
                bool newExpanded = AbeEditorGUI.Foldout(foldoutRect, expanded, label);

                if (newExpanded != expanded)
                {
                    // Keep the state from before the click for the rest of this event.
                    expandedState.value = newExpanded;
                }

                bool mixedSize;
                int oldSize = property.ValueEntry.GetCollectionCount(out mixedSize);
                bool canResize = property.ValueEntry.CanResizeCollection();

                bool oldMixedValue = EditorGUI.showMixedValue;
                EditorGUI.showMixedValue = mixedSize;

                int newSize;

                using (new EditorGUI.DisabledScope(!canResize))
                    newSize = Mathf.Max(0, EditorGUI.DelayedIntField(sizeRect, oldSize));

                EditorGUI.showMixedValue = oldMixedValue;
                EditorGUI.indentLevel = oldIndent;

                if (canResize && newSize != oldSize)
                    ResizeLater(property, newSize);

                // ---------- Elements ----------

                if (expanded)
                {
                    IReadOnlyList<AbeProperty> children = property.Children;

                    for (int i = 0; i < children.Count; i++)
                        DrawElement(children[i], i, IsCollectionProperty(children[i]));

                    DrawNativeCollectionButtons(property, oldSize, canResize);
                }

                EditorGUILayout.EndVertical();
            }
        }

        // ================================================================
        // Native Element
        // ================================================================

        private void DrawElement(AbeProperty child, int index, bool childIsCollection)
        {
            if (child == null)
                return;

            if (!childIsCollection)
                EditorGUI.indentLevel += (int)Layout.NativeElementIndent;

            child.Draw(new GUIContent($"Element {index}"));

            if (!childIsCollection)
                EditorGUI.indentLevel -= (int)Layout.NativeElementIndent;
        }

        // ================================================================
        // Native Buttons
        // ================================================================

        private void DrawNativeCollectionButtons(AbeProperty property, int oldSize, bool canResize)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.FlexibleSpace();

            using (new EditorGUI.DisabledScope(!canResize || oldSize <= 0))
            {
                if (GUILayout.Button("-", EditorStyles.miniButtonLeft, GUILayout.Width(Layout.NativeButtonWidth)))
                    ResizeLater(property, oldSize - 1);
            }

            using (new EditorGUI.DisabledScope(!canResize))
            {
                if (GUILayout.Button("+", EditorStyles.miniButtonRight, GUILayout.Width(Layout.NativeButtonWidth)))
                    ResizeLater(property, oldSize + 1);
            }

            EditorGUILayout.EndHorizontal();
        }

        private static void ResizeLater(AbeProperty property, int newSize)
        {
            property.Tree.Defer(() => property.ValueEntry.TrySetCollectionSize(newSize));
        }

        // ================================================================
        // Collection Background
        // ================================================================

        internal static void BeginCollectionBox(int depth)
        {
            Color oldColor = GUI.backgroundColor;

            GUI.backgroundColor = GetListBackgroundColor(depth);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = oldColor;
        }

        // ================================================================
        // Collection Detection
        // ================================================================

        private static bool IsCollectionProperty(AbeProperty property)
        {
            return property != null && property.IsCollection;
        }

        // ================================================================
        // List Depth
        // ================================================================

        internal static int GetListDepth(AbeProperty property)
        {
            int depth = 0;
            AbeProperty current = property.Parent;

            while (current != null)
            {
                if (IsCollectionProperty(current))
                    depth++;

                current = current.Parent;
            }

            return depth;
        }

        // ================================================================
        // List Colors
        // ================================================================

        private static Color GetListBackgroundColor(int depth)
        {
            Color baseColor = GUI.backgroundColor;

            float factor = Mathf.Max(
                Layout.BackgroundMinFactor,
                Mathf.Pow(Layout.BackgroundFactor, depth + 1));

            return new Color(
                baseColor.r * factor,
                baseColor.g * factor,
                baseColor.b * factor,
                baseColor.a);
        }
    }
}
