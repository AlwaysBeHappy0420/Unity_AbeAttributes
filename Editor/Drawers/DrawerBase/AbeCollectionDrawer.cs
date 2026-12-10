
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
            // Serialized Collection
            public static float HeaderHeight = EditorGUIUtility.singleLineHeight;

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
            public const float ElementMinFactor = 0.4f;
            public const float ElementFactor = 0.65f;
        }

        // ================================================================
        // Entry
        // ================================================================

        protected override void DrawValuePropertyLayout(AbeProperty property, GUIContent label)
        {
            if (property == null)
                return;

            Type valueType = property.ValueEntry.ValueType;
            SerializedProperty sp = property.SerializedProperty;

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
            if (sp == null)
            {
                EditorGUILayout.HelpBox(
                    "Unity Dictionary drawing requires a serialized Dictionary field. Add [SerializeField] to the field.",
                    MessageType.Warning);
                return;
            }

            float height = EditorGUI.GetPropertyHeight(sp, label, true);
            Rect rect = EditorGUILayout.GetControlRect(false, height);

            // Let Unity draw and manage the dictionary's native Key/Value UI.
            EditorGUI.PropertyField(rect, sp, label, true);
        }

        // ================================================================
        // Serialized Collection
        // Unity Native Property Drawer
        // ================================================================

        private void DrawSerializedCollection(AbeProperty property, SerializedProperty sp, GUIContent label)
        {
            if (sp == null)
                return;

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

        private void HandleMultiObjectDrop(AbeProperty property, SerializedProperty sp, Rect dropRect)
        {
            Event e = Event.current;

            if (!dropRect.Contains(e.mousePosition))
                return;

            if (e.type != EventType.DragUpdated &&
                e.type != EventType.DragPerform)
                return;

            Type elementType = GetCollectionElementType(property.ValueEntry.ValueType);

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

            int oldSize = sp.arraySize;
            sp.arraySize = oldSize + validCount;

            int elementIndex = oldSize;

            for (int i = 0; i < draggedObjects.Length; i++)
            {
                UnityEngine.Object draggedObject = draggedObjects[i];

                if (!IsValidDraggedObject(draggedObject, elementType))
                    continue;

                SerializedProperty element = sp.GetArrayElementAtIndex(elementIndex);
                element.objectReferenceValue = draggedObject;
                elementIndex++;
            }

            sp.serializedObject.ApplyModifiedProperties();
            property.ClearChildren();

            e.Use();
            GUIUtility.ExitGUI();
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

        private static Type GetCollectionElementType(Type collectionType)
        {
            if (collectionType == null)
                return null;

            if (collectionType.IsArray)
                return collectionType.GetElementType();

            if (collectionType.IsGenericType)
            {
                Type[] arguments = collectionType.GetGenericArguments();

                if (arguments.Length > 0)
                    return arguments[0];
            }

            Type enumerableType = collectionType.GetInterface("IEnumerable`1");

            if (enumerableType != null)
            {
                Type[] arguments = enumerableType.GetGenericArguments();

                if (arguments.Length > 0)
                    return arguments[0];
            }

            return null;
        }

        // ================================================================
        // Native Collection
        // ================================================================

        private void DrawNativeCollection(AbeProperty property, GUIContent label)
        {
            int listDepth = GetListDepth(property);

            using (new EditorGUI.DisabledScope(!property.State.Enabled))
            {
                DrawCollectionBackground(listDepth);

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
                bool newExpanded = EditorGUI.Foldout(foldoutRect, expanded, label, true);

                if (newExpanded != expanded)
                {
                    expandedState.value = newExpanded;
                    expanded = newExpanded;
                }

                bool mixedSize;
                int oldSize = property.ValueEntry.GetCollectionCount(out mixedSize);
                bool canResize = property.ValueEntry.CanResizeCollection();

                bool oldMixedValue = EditorGUI.showMixedValue;
                EditorGUI.showMixedValue = mixedSize;

                int newSize;

                using (new EditorGUI.DisabledScope(!canResize))
                    newSize = Mathf.Max(0, EditorGUI.IntField(sizeRect, oldSize));

                EditorGUI.showMixedValue = oldMixedValue;
                EditorGUI.indentLevel = oldIndent;

                if (canResize && newSize != oldSize)
                {
                    if (property.ValueEntry.TrySetCollectionSize(newSize))
                        property.ClearChildren();
                }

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
                {
                    if (property.ValueEntry.TrySetCollectionSize(oldSize - 1))
                        property.ClearChildren();
                }
            }

            using (new EditorGUI.DisabledScope(!canResize))
            {
                if (GUILayout.Button("+", EditorStyles.miniButtonRight, GUILayout.Width(Layout.NativeButtonWidth)))
                {
                    if (property.ValueEntry.TrySetCollectionSize(oldSize + 1))
                        property.ClearChildren();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        // ================================================================
        // Collection Background
        // ================================================================

        private void DrawCollectionBackground(int depth)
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
            if (property == null)
                return false;

            if (property.SerializedProperty != null)
                return AbeCollectionUtility.IsSerializedCollection(property.SerializedProperty);

            return AbeCollectionUtility.IsCollectionType(property.ValueEntry.ValueType);
        }

        // ================================================================
        // List Depth
        // ================================================================

        private int GetListDepth(AbeProperty property)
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

        private Color GetListBackgroundColor(int depth)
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

        private Color GetListElementBackgroundColor(int depth)
        {
            Color baseColor = GUI.backgroundColor;

            float factor = Mathf.Max(
                Layout.ElementMinFactor,
                Mathf.Pow(Layout.ElementFactor, depth + 1));

            return new Color(
                baseColor.r * factor,
                baseColor.g * factor,
                baseColor.b * factor,
                baseColor.a);
        }
    }
}
