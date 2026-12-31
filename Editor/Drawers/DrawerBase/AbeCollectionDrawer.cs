using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013
#pragma warning disable UAL0010

#endif

namespace AbeAttributes.Editor
{
    internal sealed class AbeCollectionDrawer : AbeValueDrawer<IEnumerable>
    {
        // 移动元素时，记住里面多少层的展开状态
        private const int MaxFoldoutDepth = 8;

        // 每个 AbeProperty 都有自己的 Drawer 实例，所以拖动、选中等状态可以直接放在这里
        private readonly AbeListView _listView = new AbeListView();

        // ================================================================
        // Entry
        // ================================================================

        protected override void DrawValuePropertyLayout(
            AbeProperty property,
            GUIContent label)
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
        // Dictionary
        // ================================================================

        private static bool IsDictionaryType(Type type)
        {
            return type != null &&
                   type.IsGenericType &&
                   type.GetGenericTypeDefinition() == typeof(Dictionary<,>);
        }

        private static void DrawSerializedDictionary(
            SerializedProperty sp,
            GUIContent label)
        {
            float height = EditorGUI.GetPropertyHeight(sp, label, true);
            Rect rect = EditorGUILayout.GetControlRect(false, height);

            // Let Unity draw and manage the dictionary's native Key/Value UI.
            EditorGUI.PropertyField(rect, sp, label, true);
        }

        private static void DrawReadOnlyDictionary(
            AbeProperty property,
            GUIContent label)
        {
            AbeEditorGUI.DrawDecorators(property);

            if (!(property.GetValue() is IDictionary dictionary))
            {
                EditorGUILayout.LabelField(
                    label,
                    new GUIContent(property.ValueEntry.ReadError ?? "null"));

                return;
            }

            bool expanded = property.Context.GetBool("dictionary.expanded");

            bool newExpanded = AbeEditorGUI.Foldout(
                EditorGUILayout.GetControlRect(),
                expanded,
                new GUIContent(
                    label.text + " (" + dictionary.Count + ")",
                    label.tooltip));

            if (newExpanded != expanded)
                property.Context.SetBool("dictionary.expanded", newExpanded);

            if (!expanded)
                return;

            EditorGUI.indentLevel++;

            foreach (DictionaryEntry entry in dictionary)
            {
                EditorGUILayout.LabelField(
                    entry.Key.ToString(),
                    entry.Value?.ToString() ?? "null");
            }

            EditorGUI.indentLevel--;
        }

        // ================================================================
        // Serialized Collection
        // ================================================================

        private void DrawSerializedCollection(
            AbeProperty property,
            SerializedProperty sp,
            GUIContent label)
        {
            // 元素和特性都没有用到 Abe 时交给 Unity 画：大列表更快，
            // 也不会影响其他插件的 PropertyDrawer。
            if (!property.DrawsAbeChildren)
            {
                DrawUnityCollection(
                    property,
                    sp,
                    label);

                return;
            }

            SerializedProperty sizeProperty =
                sp.FindPropertyRelative("Array.size");

            _listView.Draw(property, label, new AbeListView.Source
            {
                Expanded = sp.isExpanded,
                SetExpanded = value => sp.isExpanded = value,
                Size = sp.arraySize,
                HasMixedSize = sizeProperty != null && sizeProperty.hasMultipleDifferentValues,
                CanResize = true,
                Resize = size =>
                {
                    ResizeSerialized(sp, size);
                    property.Tree.NotifyChanged(property, false);
                },
                Move = (from, to) =>
                {
                    MoveElement(sp, from, to);
                    property.Tree.NotifyChanged(property, false);
                },
                OnHeader = rect => HandleMultiObjectDrop(property, sp, rect)
            });
        }

        private static void DrawUnityCollection(
            AbeProperty property,
            SerializedProperty sp,
            GUIContent label)
        {
            float height = EditorGUI.GetPropertyHeight(sp, label, true);
            Rect rect = EditorGUILayout.GetControlRect(false, height);

            HandleMultiObjectDrop(
                property,
                sp,
                new Rect(
                    rect.x,
                    rect.y,
                    rect.width,
                    EditorGUIUtility.singleLineHeight));

            EditorGUI.PropertyField(rect, sp, label, true);
        }

        internal static void ResizeSerialized(
            SerializedProperty list,
            int size)
        {
            int oldSize = list.arraySize;
            list.arraySize = size;

            // Unity 用最后一个元素填充新元素。[SerializeReference] 会因此变成
            // 两个元素共用同一个对象，改一个另一个也变，所以新元素从空开始
            for (int i = oldSize; i < size; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);

                if (element.propertyType == SerializedPropertyType.ManagedReference)
                    element.managedReferenceValue = null;
            }
        }

        // MoveArrayElement 不会移动 isExpanded（它按路径保存），所以跟着元素一起搬，
        // 包括元素里面每一层的展开状态
        internal static void MoveElement(
            SerializedProperty list,
            int from,
            int to)
        {
            int first = Mathf.Min(from, to);
            int last = Mathf.Max(from, to);

            // 只有这个范围里的元素会换位置
            List<HashSet<string>> expanded = new List<HashSet<string>>();

            for (int i = first; i <= last; i++)
                expanded.Add(GetExpandedPaths(list.GetArrayElementAtIndex(i)));

            HashSet<string> moved = expanded[from - first];
            expanded.RemoveAt(from - first);
            expanded.Insert(to - first, moved);

            list.MoveArrayElement(from, to);

            for (int i = first; i <= last; i++)
                SetExpandedPaths(list.GetArrayElementAtIndex(i), expanded[i - first]);
        }

        // 路径相对于元素本身，元素自己是空字符串
        private static HashSet<string> GetExpandedPaths(SerializedProperty element)
        {
            HashSet<string> result = new HashSet<string>();

            foreach (SerializedProperty property in GetSelfAndChildren(element))
            {
                if (property.isExpanded)
                    result.Add(property.propertyPath.Substring(element.propertyPath.Length));
            }

            return result;
        }

        private static void SetExpandedPaths(
            SerializedProperty element,
            HashSet<string> expanded)
        {
            foreach (SerializedProperty property in GetSelfAndChildren(element))
            {
                bool isExpanded = expanded.Contains(
                    property.propertyPath.Substring(element.propertyPath.Length));

                if (property.isExpanded != isExpanded)
                    property.isExpanded = isExpanded;
            }
        }

        private static IEnumerable<SerializedProperty> GetSelfAndChildren(SerializedProperty element)
        {
            yield return element;

            if (!element.hasVisibleChildren)
                yield break;

            SerializedProperty current = element.Copy();
            SerializedProperty end = element.GetEndProperty();
            string prefix = element.propertyPath + ".";

            // [SerializeReference] 的物件可以互相引用，所以限制深度，否则永远走不完
            while (current.NextVisible(current.depth - element.depth < MaxFoldoutDepth) &&
                   !SerializedProperty.EqualContents(current, end) &&
                   current.propertyPath.StartsWith(prefix, StringComparison.Ordinal))
            {
                yield return current;
            }
        }

        // ================================================================
        // Native Collection
        // ================================================================

        private void DrawNativeCollection(
            AbeProperty property,
            GUIContent label)
        {
            int size = property.ValueEntry.GetCollectionCount(
                out bool mixed);

            bool canResize =
                property.ValueEntry.CanResizeCollection();

            SavedBool state =
                property.Context.GetSavedBool(
                    "collection.expanded",
                    false);

            _listView.Draw(property, label, new AbeListView.Source
            {
                Expanded = state.value,
                SetExpanded = value => state.value = value,
                Size = size,
                HasMixedSize = mixed,
                CanResize = canResize,
                Resize = newSize => property.ValueEntry.TrySetCollectionSize(newSize),
                Move = (from, to) => property.ValueEntry.TryMoveCollectionElement(from, to)
            });
        }

        // ================================================================
        // Multi Object Drop
        // ================================================================

        private static void HandleMultiObjectDrop(
            AbeProperty property,
            SerializedProperty sp,
            Rect dropRect)
        {
            Event e = Event.current;

            if (!dropRect.Contains(e.mousePosition))
                return;

            if (e.type != EventType.DragUpdated &&
                e.type != EventType.DragPerform)
                return;

            Type elementType = AbeCollectionUtility.GetElementType(
                property.ValueEntry.ValueType);

            if (elementType == null ||
                !typeof(UnityEngine.Object).IsAssignableFrom(elementType))
                return;

            UnityEngine.Object[] draggedObjects =
                DragAndDrop.objectReferences;

            if (draggedObjects == null ||
                draggedObjects.Length == 0)
                return;

            int validCount = CountValidDraggedObjects(
                draggedObjects,
                elementType);

            if (validCount <= 0)
                return;

            DragAndDrop.visualMode =
                DragAndDropVisualMode.Copy;

            if (e.type != EventType.DragPerform)
            {
                e.Use();
                return;
            }

            DragAndDrop.AcceptDrag();

            e.Use();

            property.Tree.Defer(
                () => AddDraggedObjects(
                    property,
                    sp,
                    draggedObjects,
                    elementType,
                    validCount));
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
                if (!IsValidDraggedObject(
                    draggedObjects[i],
                    elementType))
                    continue;

                sp.GetArrayElementAtIndex(elementIndex).objectReferenceValue =
                    draggedObjects[i];

                elementIndex++;
            }

            property.Tree.NotifyChanged(property, false);
        }

        private static int CountValidDraggedObjects(
            UnityEngine.Object[] draggedObjects,
            Type elementType)
        {
            int count = 0;

            for (int i = 0; i < draggedObjects.Length; i++)
            {
                if (IsValidDraggedObject(
                    draggedObjects[i],
                    elementType))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool IsValidDraggedObject(
            UnityEngine.Object draggedObject,
            Type elementType)
        {
            return draggedObject != null &&
                   elementType.IsAssignableFrom(
                       draggedObject.GetType());
        }
    }
}
