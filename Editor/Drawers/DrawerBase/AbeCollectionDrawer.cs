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

            // 超过 MinPagedSize 个元素时分页，每页 PageSize 个
            public const int PageSize = 50;
            public const int MinPagedSize = 100;

            // 移动元素时，记住里面多少层的展开状态
            public const int MaxFoldoutDepth = 8;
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
            public static readonly Color SelectionColor = new Color(0.24f, 0.49f, 0.91f, 0.25f);
        }

        private static readonly GUIContent TempContent = new GUIContent();

        // ================================================================
        // Reorder State
        // ================================================================

        private sealed class ReorderState
        {
            public int DragIndex = -1;
            public int InsertIndex = -1;

            // 点击手柄选中的元素（整个列表里的索引），"-" 会删除它
            public int Selected = -1;

            public int Page;

            // TableList 的总宽度，Layout 事件还不知道宽度，所以记住上一次的
            public float TableWidth;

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
                    ResizeSerialized(sp, Mathf.Max(0, n));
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
            while (current.NextVisible(current.depth - element.depth < Layout.MaxFoldoutDepth) &&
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

            // 标题和元素都自己留了箭头的位置，所以在框里也要用同样的箭头偏移
            using var margin = new AbeFoldoutMarginScope(true);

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
                    DrawElements(
                        property,
                        children,
                        header.width,
                        listId,
                        moveLater);
                }

                GUILayout.Space(Layout.ElementSpacing);
            }

            EditorGUILayout.EndVertical();

            // ---------- Footer（挂在外框底部右侧） ----------

            if (expanded)
            {
                DrawFooter(
                    size,
                    canResize,
                    () =>
                    {
                        // 新元素在最后一页
                        _reorder.Page = size / Layout.PageSize;
                        resizeLater(size + 1);
                    },
                    () => property.Tree.Defer(
                        () => RemoveSelected(size, resize, move)));
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            EditorGUI.indentLevel = oldIndent;
        }

        private void DrawElements(
            AbeProperty property,
            IReadOnlyList<AbeProperty> children,
            float width,
            int listId,
            Action<int, int> moveLater)
        {
            int size = children.Count;

            if (size == 0)
            {
                GUILayout.Label(
                    "List is Empty",
                    EditorStyles.centeredGreyMiniLabel);
            }

            int first = 0;
            int count = size;

            if (size > Layout.MinPagedSize)
                DrawPages(size, out first, out count);

            bool isTable =
                size > 0 &&
                property.HasAttribute<TableListAttribute>() &&
                children[0] != null &&
                !children[0].IsCollection &&
                !IsSimpleProperty(children[0]);

            float columnWidth = isTable
                ? DrawTableHeader(children[0], width)
                : 0f;

            _reorder.EnsureCount(count);

            for (int i = 0; i < count; i++)
            {
                int index = first + i;

                GUILayout.Space(Layout.ElementSpacing);

                Rect elementRect = isTable
                    ? DrawTableRow(children[index], index, columnWidth)
                    : DrawElement(children[index], index);

                if (Event.current.type != EventType.Layout)
                    _reorder.Rects[i] = elementRect;
            }

            HandleReorder(
                listId,
                _reorder,
                first,
                count,
                moveLater);
        }

        // 没有选中时删除最后一个，和 Unity 的列表一样
        private void RemoveSelected(
            int size,
            Action<int> resize,
            Action<int, int> move)
        {
            int index = _reorder.Selected;
            int last = size - 1;

            if (index >= 0 && index < last)
                move(index, last);

            resize(last);

            if (index >= last)
                _reorder.Selected = last - 1;
        }

        private void DrawSelection(
            Rect rect,
            int index)
        {
            if (Event.current.type == EventType.Repaint &&
                _reorder.Selected == index)
            {
                EditorGUI.DrawRect(rect, ListStyles.SelectionColor);
            }
        }

        // ================================================================
        // Pages
        // ================================================================

        private void DrawPages(
            int size,
            out int first,
            out int count)
        {
            int pageCount = (size + Layout.PageSize - 1) / Layout.PageSize;
            int page = Mathf.Clamp(_reorder.Page, 0, pageCount - 1);

            first = page * Layout.PageSize;
            count = Mathf.Min(Layout.PageSize, size - first);

            // 翻页不会修改数据，ReadOnly 时也要能用
            bool oldEnabled = GUI.enabled;

            EditorGUILayout.BeginHorizontal();

            GUI.enabled = page > 0;

            if (GUILayout.Button("<", EditorStyles.miniButtonLeft, GUILayout.Width(Layout.ButtonWidth)))
                GoToPage(page - 1);

            GUI.enabled = page < pageCount - 1;

            if (GUILayout.Button(">", EditorStyles.miniButtonRight, GUILayout.Width(Layout.ButtonWidth)))
                GoToPage(page + 1);

            GUI.enabled = oldEnabled;

            GUILayout.Label(
                first + " - " + (first + count - 1) + " / " + size,
                EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        private void GoToPage(int page)
        {
            _reorder.Page = page;

            // 看不见的元素不能留在选中状态，否则 "-" 会删除它
            _reorder.Selected = -1;
        }

        // ================================================================
        // Table
        // ================================================================

        private float DrawTableHeader(
            AbeProperty firstElement,
            float width)
        {
            if (Event.current.type == EventType.Repaint &&
                !Mathf.Approximately(_reorder.TableWidth, width))
            {
                // 宽度变了，下一次 Layout 才能用新的宽度排列
                _reorder.TableWidth = width;
                RepaintFocusedWindow();
            }

            IReadOnlyList<AbeProperty> columns = firstElement.Children;

            int visible = 0;

            for (int i = 0; i < columns.Count; i++)
            {
                if (!columns[i].IsHiddenInInspector)
                    visible++;
            }

            float available =
                (_reorder.TableWidth > 0f
                    ? _reorder.TableWidth
                    : EditorGUIUtility.currentViewWidth * 0.8f)
                - Layout.HandleHitWidth;

            float columnWidth = Mathf.Max(
                20f,
                available / Mathf.Max(1, visible) - Layout.HeaderGap);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(Layout.HandleHitWidth);

            for (int i = 0; i < columns.Count; i++)
            {
                if (columns[i].IsHiddenInInspector)
                    continue;

                GUILayout.Label(
                    columns[i].Kind == AbePropertyKind.Method
                        ? GUIContent.none
                        : columns[i].DefaultLabel,
                    EditorStyles.miniLabel,
                    GUILayout.Width(columnWidth));
            }

            EditorGUILayout.EndHorizontal();
            return columnWidth;
        }

        private Rect DrawTableRow(
            AbeProperty element,
            int index,
            float columnWidth)
        {
            Rect rect = EditorGUILayout.BeginHorizontal();

            DrawSelection(rect, index);
            DrawHandle();

            IReadOnlyList<AbeProperty> cells = element.Children;

            // 箭头画在格子里面，不要压到左边的格子。结束时也会还原 labelWidth
            using var margin = new AbeFoldoutMarginScope(false);

            // Unity 按“标签宽度 + 字段宽度”计算控件的最小宽度，
            // 不调小的话，窄的列会盖住旁边的列
            float oldFieldWidth = EditorGUIUtility.fieldWidth;
            EditorGUIUtility.fieldWidth = 10f;

            for (int i = 0; i < cells.Count; i++)
            {
                if (cells[i].IsHiddenInInspector)
                    continue;

                // 被 ShowIf 隐藏的格子也保留位置，这样各列才能对齐
                EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));

                EditorGUIUtility.labelWidth = IsSimpleProperty(cells[i])
                    ? 1f
                    : columnWidth * 0.4f;

                cells[i].Draw(
                    cells[i].Kind == AbePropertyKind.Method
                        ? null
                        : GUIContent.none);

                EditorGUILayout.EndVertical();
            }

            EditorGUIUtility.fieldWidth = oldFieldWidth;

            EditorGUILayout.EndHorizontal();
            return rect;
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
            int first,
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
                            state.Selected = first + i;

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
                        {
                            move(first + from, first + to);
                            state.Selected = first + to;
                        }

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

                        Rect firstRow = state.Rects[0];

                        EditorGUI.DrawRect(
                            new Rect(
                                firstRow.x,
                                y - Layout.InsertLineHeight * 0.5f,
                                firstRow.width,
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
            Action add,
            Action remove)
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
                    add();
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
                    remove();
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

            DrawSelection(rect, index);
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

            DrawSelection(rect, index);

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
            if (property.Kind == AbePropertyKind.Method)
                return true;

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
