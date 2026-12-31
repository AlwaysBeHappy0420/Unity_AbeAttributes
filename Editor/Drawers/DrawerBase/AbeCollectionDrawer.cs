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
        private static class Layout
        {
            public const float HeaderHeight = 20f;
            public const float FooterHeight = 16f;
            public const float FooterButtonHeight = 13f;
            public const float SizeWidthMax = 56f;
            public const float SizeWidthMin = 24f;
            public const float HeaderGap = 4f;
            public const float ElementSpacing = 2f;
            public const float ButtonWidth = 24f;
            public const float EdgePadding = 4f;
            public const float IndentWidth = 15f;
            public const float HandleWidth = 16f;
            public const float HandleHitWidth = 22f;
            public const float FoldoutArrowOffset = 12f;
            public const float InsertLineHeight = 2f;
        }

        private static class ListStyles
        {
            public static readonly GUIStyle Header = new GUIStyle("RL Header");
            public static readonly GUIStyle Footer = new GUIStyle("RL Footer");
            public static readonly GUIStyle FooterButton = new GUIStyle("RL FooterButton");
            public static readonly GUIStyle DragHandle = new GUIStyle("RL DragHandle");

            public static readonly GUIStyle HeaderFoldout =
                new GUIStyle(EditorStyles.foldout)
                {
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip
                };

            public static readonly GUIContent Plus = EditorGUIUtility.IconContent("Toolbar Plus");
            public static readonly GUIContent Minus = EditorGUIUtility.IconContent("Toolbar Minus");

            public static readonly Color InsertLineColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            public static readonly Color DragDimColor = new Color(0f, 0f, 0f, 0.25f);
        }

        private static readonly GUIContent TempContent = new GUIContent();

        // ================================================================
        // Reorder State
        // ================================================================

        private sealed class ReorderState
        {
            public int DragIndex = -1;
            public int InsertIndex = -1;
            public readonly List<Rect> Rects = new List<Rect>();

            public void EnsureCount(int count)
            {
                while (Rects.Count < count)
                    Rects.Add(default);

                if (Rects.Count > count)
                    Rects.RemoveRange(count, Rects.Count - count);
            }
        }

        // 每个 AbeProperty 都有自己的 Drawer 实例，所以状态可以直接放在字段里
        private readonly ReorderState _reorder = new ReorderState();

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

            DrawListShell(
                property,
                label,
                sp.isExpanded,
                v => sp.isExpanded = v,
                sp.arraySize,
                sizeProperty != null &&
                sizeProperty.hasMultipleDifferentValues,
                true,
                n =>
                {
                    sp.arraySize = Mathf.Max(0, n);
                    property.Tree.NotifyChanged(property, false);
                },
                (from, to) =>
                {
                    MoveElement(sp, from, to);
                    property.Tree.NotifyChanged(property, false);
                },
                headerRect => HandleMultiObjectDrop(
                    property,
                    sp,
                    headerRect));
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

        // MoveArrayElement 不会移动 isExpanded（它按索引保存），所以跟着元素一起搬
        internal static void MoveElement(
            SerializedProperty list,
            int from,
            int to)
        {
            List<bool> expanded = new List<bool>();

            for (int i = 0; i < list.arraySize; i++)
                expanded.Add(list.GetArrayElementAtIndex(i).isExpanded);

            bool moved = expanded[from];
            expanded.RemoveAt(from);
            expanded.Insert(to, moved);

            list.MoveArrayElement(from, to);

            for (int i = 0; i < expanded.Count; i++)
                list.GetArrayElementAtIndex(i).isExpanded = expanded[i];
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

            DrawListShell(
                property,
                label,
                state.value,
                v => state.value = v,
                size,
                mixed,
                canResize,
                n => property.ValueEntry.TrySetCollectionSize(
                    Mathf.Max(0, n)),
                (from, to) => property.ValueEntry.TryMoveCollectionElement(
                    from,
                    to),
                null);
        }

        // ================================================================
        // Shared Unity-style List Shell
        // ================================================================

        private void DrawListShell(
            AbeProperty property,
            GUIContent label,
            bool expanded,
            Action<bool> setExpanded,
            int size,
            bool mixedSize,
            bool canResize,
            Action<int> resize,
            Action<int, int> move,
            Action<Rect> onHeader)
        {
            AbeEditorGUI.DrawDecorators(property);

            int oldIndent = EditorGUI.indentLevel;

            // 每个列表固定一个 controlId，用于拖动的 hotControl
            int listId = GUIUtility.GetControlID(FocusType.Passive);

            // 增删和移动都等这个 GUI 事件画完再执行，中途不会改变控件数量
            Action<int> resizeLater =
                n => property.Tree.Defer(() => resize(n));

            Action<int, int> moveLater =
                (from, to) => property.Tree.Defer(() => move(from, to));

            // 外部缩进改用布局空白实现，内部统一从 indent 0 开始
            EditorGUI.indentLevel = 0;

            EditorGUILayout.BeginHorizontal();

            if (oldIndent > 0)
                GUILayout.Space(oldIndent * Layout.IndentWidth);

            EditorGUILayout.BeginVertical();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // ---------- Header ----------

            Rect header = EditorGUILayout.GetControlRect(
                false,
                Layout.HeaderHeight);

            onHeader?.Invoke(header);

            if (Event.current.type == EventType.Repaint)
            {
                ListStyles.Header.Draw(
                    header,
                    false,
                    false,
                    false,
                    false);
            }

            Rect inner = new Rect(
                header.x + Layout.EdgePadding,
                header.y + 1f,
                header.width - Layout.EdgePadding * 2f,
                header.height - 2f);

            // label 完整宽度（含 foldout 内边距）
            float labelFullWidth = CalcLabelWidth(label);

            // size 用 label 显示完之后剩下的空间，限制在 [Min, Max]
            float leftover =
                inner.width
                - Layout.FoldoutArrowOffset
                - labelFullWidth
                - Layout.HeaderGap;

            float sizeWidth = Mathf.Clamp(
                leftover,
                Layout.SizeWidthMin,
                Layout.SizeWidthMax);

            Rect sizeRect = new Rect(
                inner.xMax - sizeWidth,
                inner.y,
                sizeWidth,
                inner.height);

            // Foldout 的箭头画在矩形左侧外面，整体右移让箭头留在 header 内
            Rect foldoutRect = new Rect(
                inner.x + Layout.FoldoutArrowOffset,
                inner.y,
                Mathf.Max(
                    0f,
                    inner.width
                    - Layout.FoldoutArrowOffset
                    - sizeWidth
                    - Layout.HeaderGap),
                inner.height);

            // size 已经缩到最小后，label 才会被截断
            GUIContent foldoutLabel = FitLabel(
                label,
                foldoutRect.width);

            // BeginProperty 提供 Prefab 改动的加粗和右键菜单
            if (property.SerializedProperty != null)
            {
                foldoutLabel = EditorGUI.BeginProperty(
                    foldoutRect,
                    foldoutLabel,
                    property.SerializedProperty);
            }

            bool newExpanded = AbeEditorGUI.Foldout(
                foldoutRect,
                expanded,
                foldoutLabel,
                ListStyles.HeaderFoldout);

            if (property.SerializedProperty != null)
                EditorGUI.EndProperty();

            // 本次事件仍按点击前的 expanded 绘制，避免和 Layout 的控件数量不一致
            if (newExpanded != expanded)
                setExpanded(newExpanded);

            bool oldMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = mixedSize;

            EditorGUI.BeginChangeCheck();

            int newSize;

            using (new EditorGUI.DisabledScope(!canResize))
            {
                newSize = EditorGUI.DelayedIntField(
                    sizeRect,
                    size);
            }

            bool sizeChanged = EditorGUI.EndChangeCheck();

            EditorGUI.showMixedValue = oldMixed;

            if (sizeChanged && canResize)
                resizeLater(newSize);

            // ---------- Body ----------

            if (expanded)
            {
                IReadOnlyList<AbeProperty> children =
                    property.Children;

                if (children.Count == size)
                {
                    _reorder.EnsureCount(children.Count);

                    if (size == 0)
                    {
                        GUILayout.Label(
                            "List is Empty",
                            EditorStyles.centeredGreyMiniLabel);
                    }

                    for (int i = 0; i < children.Count; i++)
                    {
                        GUILayout.Space(Layout.ElementSpacing);

                        Rect elementRect = DrawElement(
                            children[i],
                            i);

                        if (Event.current.type != EventType.Layout)
                            _reorder.Rects[i] = elementRect;
                    }

                    HandleReorder(
                        listId,
                        _reorder,
                        children.Count,
                        moveLater);
                }

                GUILayout.Space(Layout.ElementSpacing);
            }

            EditorGUILayout.EndVertical();

            // ---------- Footer（挂在外框底部右侧） ----------

            if (expanded)
                DrawFooter(size, canResize, resizeLater);

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            EditorGUI.indentLevel = oldIndent;
        }

        // ================================================================
        // Responsive Label
        // ================================================================

        private static float CalcLabelWidth(GUIContent label)
        {
            if (label == null || string.IsNullOrEmpty(label.text))
                return 0f;

            return ListStyles.HeaderFoldout.CalcSize(label).x;
        }

        // 宽度不够时截断并加 "…"，截断后用 tooltip 保留完整名字
        private static GUIContent FitLabel(
            GUIContent label,
            float width)
        {
            if (label == null || string.IsNullOrEmpty(label.text))
                return label;

            // Layout 事件里还没有真正的宽度，不需要计算
            if (Event.current.type == EventType.Layout)
                return label;

            GUIStyle style = ListStyles.HeaderFoldout;

            TempContent.text = label.text;
            TempContent.tooltip = label.tooltip;
            TempContent.image = label.image;

            if (style.CalcSize(TempContent).x <= width)
                return TempContent;

            string full = label.text;

            int length = full.Length;

            while (length > 0)
            {
                length--;

                TempContent.text = full.Substring(0, length) + "…";

                if (style.CalcSize(TempContent).x <= width)
                    break;
            }

            if (length <= 0)
                TempContent.text = string.Empty;

            if (string.IsNullOrEmpty(TempContent.tooltip))
                TempContent.tooltip = full;

            return TempContent;
        }

        // ================================================================
        // Reorder
        // ================================================================

        private static void HandleReorder(
            int id,
            ReorderState state,
            int count,
            Action<int, int> move)
        {
            Event e = Event.current;

            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    {
                        if (e.button != 0)
                            break;

                        for (int i = 0; i < count; i++)
                        {
                            Rect r = state.Rects[i];

                            Rect hit = new Rect(
                                r.x,
                                r.y,
                                Layout.HandleHitWidth,
                                r.height);

                            if (!hit.Contains(e.mousePosition))
                                continue;

                            state.DragIndex = i;
                            state.InsertIndex = i;

                            GUIUtility.hotControl = id;
                            e.Use();
                            RepaintFocusedWindow();
                            break;
                        }

                        break;
                    }

                case EventType.MouseDrag:
                    {
                        if (GUIUtility.hotControl != id)
                            break;

                        state.InsertIndex = GetInsertIndex(
                            state.Rects,
                            e.mousePosition.y);

                        e.Use();
                        RepaintFocusedWindow();
                        break;
                    }

                case EventType.MouseUp:
                    {
                        if (GUIUtility.hotControl != id)
                            break;

                        GUIUtility.hotControl = 0;
                        e.Use();

                        int from = state.DragIndex;
                        int to = GetTargetIndex(from, state.InsertIndex);

                        state.DragIndex = -1;
                        state.InsertIndex = -1;

                        if (from >= 0 && to >= 0 && to < count && to != from)
                            move(from, to);

                        RepaintFocusedWindow();
                        break;
                    }

                case EventType.KeyDown:
                    {
                        // Esc 取消拖动
                        if (GUIUtility.hotControl != id ||
                            e.keyCode != KeyCode.Escape)
                            break;

                        GUIUtility.hotControl = 0;
                        state.DragIndex = -1;
                        state.InsertIndex = -1;

                        e.Use();
                        RepaintFocusedWindow();
                        break;
                    }

                case EventType.Repaint:
                    {
                        if (GUIUtility.hotControl != id ||
                            state.DragIndex < 0 ||
                            state.DragIndex >= count)
                            break;

                        EditorGUI.DrawRect(
                            state.Rects[state.DragIndex],
                            ListStyles.DragDimColor);

                        float y = state.InsertIndex <= 0
                            ? state.Rects[0].y
                            : state.Rects[state.InsertIndex - 1].yMax;

                        Rect first = state.Rects[0];

                        EditorGUI.DrawRect(
                            new Rect(
                                first.x,
                                y - Layout.InsertLineHeight * 0.5f,
                                first.width,
                                Layout.InsertLineHeight),
                            ListStyles.InsertLineColor);

                        break;
                    }
            }
        }

        // 返回鼠标所在的行间空隙：0 在第一行上方，rows.Count 在最后一行下方
        internal static int GetInsertIndex(
            IReadOnlyList<Rect> rows,
            float mouseY)
        {
            int index = 0;

            for (int i = 0; i < rows.Count; i++)
            {
                if (mouseY > rows[i].center.y)
                    index = i + 1;
            }

            return index;
        }

        // 空隙换算成移动后的索引：先取出元素，它后面的行都会上移一位
        internal static int GetTargetIndex(
            int from,
            int insertIndex)
        {
            return insertIndex > from
                ? insertIndex - 1
                : insertIndex;
        }

        private static void RepaintFocusedWindow()
        {
            if (EditorWindow.focusedWindow != null)
                EditorWindow.focusedWindow.Repaint();
        }

        // ================================================================
        // Footer
        // ================================================================

        private static void DrawFooter(
            int size,
            bool canResize,
            Action<int> resize)
        {
            Rect row = GUILayoutUtility.GetRect(
                0f,
                Layout.FooterHeight - 2f,
                GUILayout.ExpandWidth(true));

            float width = Layout.ButtonWidth * 2f + 8f;

            // 上移 1px，略微压住外框底边
            Rect footer = new Rect(
                row.xMax - width - Layout.EdgePadding,
                row.y - 1f,
                width,
                Layout.FooterHeight);

            if (Event.current.type == EventType.Repaint)
            {
                ListStyles.Footer.Draw(
                    footer,
                    false,
                    false,
                    false,
                    false);
            }

            Rect plus = new Rect(
                footer.x + 4f,
                footer.y,
                Layout.ButtonWidth,
                Layout.FooterButtonHeight);

            Rect minus = new Rect(
                plus.xMax,
                footer.y,
                Layout.ButtonWidth,
                Layout.FooterButtonHeight);

            using (new EditorGUI.DisabledScope(!canResize))
            {
                if (GUI.Button(
                    plus,
                    ListStyles.Plus,
                    ListStyles.FooterButton))
                {
                    resize(size + 1);
                }
            }

            using (new EditorGUI.DisabledScope(
                !canResize || size <= 0))
            {
                if (GUI.Button(
                    minus,
                    ListStyles.Minus,
                    ListStyles.FooterButton))
                {
                    resize(size - 1);
                }
            }
        }

        // ================================================================
        // Element
        // ================================================================

        private Rect DrawElement(
            AbeProperty child,
            int index)
        {
            if (child == null)
                return default;

            bool childIsCollection = child.IsCollection;
            bool isSimple = !childIsCollection && IsSimpleProperty(child);

            if (isSimple)
                return DrawSimpleElement(child, index);

            return DrawComplexElement(child, index, childIsCollection);
        }

        // ---------- 单项：无 box，只有手柄 + 字段 ----------

        private Rect DrawSimpleElement(
            AbeProperty child,
            int index)
        {
            Rect rect = EditorGUILayout.BeginHorizontal();

            DrawHandle();

            EditorGUILayout.BeginVertical();

            EditorGUI.indentLevel = 1;

            child.Draw(
                new GUIContent($"Element {index}"));

            EditorGUI.indentLevel = 0;

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            return rect;
        }

        // ---------- 复杂元素 / 嵌套集合：box ----------

        private Rect DrawComplexElement(
            AbeProperty child,
            int index,
            bool childIsCollection)
        {
            Rect rect = EditorGUILayout.BeginVertical(
                EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();

            DrawHandle();

            EditorGUILayout.BeginVertical();

            // 子列表贴齐元素内容区；普通字段留出 foldout 箭头位
            EditorGUI.indentLevel = childIsCollection ? 0 : 1;

            child.Draw(
                GetElementLabel(
                    child,
                    index,
                    childIsCollection));

            EditorGUI.indentLevel = 0;

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();

            return rect;
        }

        // 第一个子属性是 string / enum 时，用它的值替代 "Element N"
        private static GUIContent GetElementLabel(
            AbeProperty child,
            int index,
            bool childIsCollection)
        {
            if (!childIsCollection)
            {
                string text = TryGetFirstChildText(child);

                if (!string.IsNullOrEmpty(text))
                    return new GUIContent(text);
            }

            return new GUIContent($"Element {index}");
        }

        private static string TryGetFirstChildText(
            AbeProperty element)
        {
            IReadOnlyList<AbeProperty> children =
                element.Children;

            if (children == null || children.Count == 0)
                return null;

            AbeProperty first = children[0];

            if (first == null ||
                first.Kind == AbePropertyKind.Method)
                return null;

            AbeValueEntry entry = first.ValueEntry;

            if (entry == null)
                return null;

            Type type = entry.ValueType;

            if (type == null ||
                (type != typeof(string) && !type.IsEnum))
                return null;

            // 多选且值不同时，不显示任何一个
            if (entry.HasMultipleDifferentValues)
                return null;

            object value = entry.GetValue();

            return value?.ToString();
        }

        private static void DrawHandle()
        {
            Rect handle = GUILayoutUtility.GetRect(
                Layout.HandleWidth,
                0f,
                GUILayout.Width(Layout.HandleWidth),
                GUILayout.ExpandHeight(true));

            if (Event.current.type != EventType.Repaint)
                return;

            ListStyles.DragHandle.Draw(
                new Rect(
                    handle.x + 2f,
                    handle.y + 6f,
                    10f,
                    6f),
                false,
                false,
                false,
                false);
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

        // ================================================================
        // Property Detection
        // ================================================================

        // 单项：一行就能画完（int / string / enum / 对象引用 等），不需要外框。
        // 不能用 Children 判断：string 和对象引用在 Unity 内部也有子属性。
        private static bool IsSimpleProperty(
            AbeProperty property)
        {
            if (property.SerializedProperty != null)
            {
                SerializedPropertyType type =
                    property.SerializedProperty.propertyType;

                return type != SerializedPropertyType.Generic &&
                       type != SerializedPropertyType.ManagedReference;
            }

            return property.ValueEntry.GetValue() == null ||
                   AbeValueFieldRegistry.CanDraw(
                       property.ValueType);
        }
    }
}
