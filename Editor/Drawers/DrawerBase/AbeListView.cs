using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Draws a list that looks and behaves like Unity's own one, with elements that are drawn
    /// by Abe.
    ///
    /// Unity's ReorderableList needs the height of every element before it draws them. Abe
    /// only knows it afterwards, so the list cannot be used directly. Instead this uses the
    /// same styles and sizes with automatic layout.
    /// </summary>
    internal sealed class AbeListView
    {
        /// <summary>What is drawn, and how to change it.</summary>
        public struct Source
        {
            public bool Expanded;
            public Action<bool> SetExpanded;
            public int Size;
            public bool HasMixedSize;
            public bool CanResize;
            public Action<int> Resize;

            /// <summary>Receives the old index and the index after the move.</summary>
            public Action<int, int> Move;

            /// <summary>Optional, for objects that are dropped onto the header.</summary>
            public Action<Rect> OnHeader;
        }

        // Taken from UnityEditorInternal.ReorderableList and ReorderableListWrapper.
        private static class Sizes
        {
            public const float Header = 18f;
            public const float HeaderSpacing = 3f;
            public const float SizeField = 48f;
            public const float EmptyHeader = 2f;
            public const float TopPadding = 1f;
            public const float BottomPadding = 4f;
            public const float Border = 1f;
            public const float Row = 20f;
            public const float EmptyRow = 21f;
            public const float RowPadding = 1f;
            public const float Handle = 20f;
            public const float FoldoutSpace = 8f;
            public const float Padding = 6f;
            public const float Footer = 20f;
            public const float FooterMargin = 10f;
            public const float FooterPadding = 4f;
            public const float ButtonWidth = 25f;
            public const float ButtonHeight = 16f;

            /// <summary>Space between two controls with automatic layout.</summary>
            public const float ControlMargin = 2f;

            // How fast other elements make room for the dragged one, per redraw.
            public const float SlideSpeed = 0.1f;
            public const float SlideSnap = 0.5f;
        }

        // Unity only draws the visible part of a long list. Automatic layout has to draw all
        // elements, so long lists are split into pages.
        private const int PageSize = 50;
        private const int MinPagedSize = 100;

        private static readonly int ListHash = "AbeListView".GetHashCode();

        private static ReorderableList.Defaults _defaults;

        private static ReorderableList.Defaults Defaults => _defaults ??= new ReorderableList.Defaults();

        // Rows are the elements of the current page. Their position is only known after the
        // Layout event, so the last one is remembered.
        private readonly List<float> _rowHeights = new List<float>();
        private float _rowsTop;
        private float _width;

        // Indices in the whole list. The last one is the active element.
        private readonly List<int> _selection = new List<int>();
        private int _page;

        private bool _isDragging;
        private int _draggedRow;
        private int _dropRow;
        private float _grabOffset;
        private float _draggedTop;
        private readonly List<float> _slideOffsets = new List<float>();

        public void Draw(AbeProperty property, GUIContent label, Source source)
        {
            AbeEditorGUI.DrawDecorators(property);

            int id = GUIUtility.GetControlID(ListHash, FocusType.Passive);
            int oldIndent = EditorGUI.indentLevel;

            EditorGUILayout.BeginHorizontal();

            if (oldIndent > 0)
                GUILayout.Space(oldIndent * AbeEditorGUI.IndentLength);

            EditorGUILayout.BeginVertical();
            EditorGUI.indentLevel = 0;

            DrawHeader(property, label, source);

            // The state from before a click, so that this event keeps its controls.
            if (source.Expanded)
                DrawBody(property, source, id);

            EditorGUI.indentLevel = oldIndent;
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ================================================================
        // Header
        // ================================================================

        private static void DrawHeader(AbeProperty property, GUIContent label, Source source)
        {
            Rect rect = EditorGUILayout.GetControlRect(false, Sizes.Header);
            Rect sizeRect = new Rect(rect.xMax - Sizes.SizeField, rect.y, Sizes.SizeField, rect.height);

            source.OnHeader?.Invoke(rect);

            // The background goes below the size field, but a click there must not close the
            // list.
            Rect foldoutRect = rect;

            if (Event.current.type != EventType.Repaint)
                foldoutRect.xMax = sizeRect.x - Sizes.Padding;

            bool isSerialized = property.SerializedProperty != null;

            if (isSerialized)
                EditorGUI.BeginProperty(rect, GUIContent.none, property.SerializedProperty);

            bool expanded = AbeEditorGUI.FoldoutHeader(foldoutRect, source.Expanded, label);

            if (isSerialized)
                EditorGUI.EndProperty();

            if (expanded != source.Expanded)
                source.SetExpanded(expanded);

            DrawSize(property, source, sizeRect);
        }

        private static void DrawSize(AbeProperty property, Source source, Rect rect)
        {
            bool oldMixedValue = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = source.HasMixedSize;

            using (new EditorGUI.DisabledScope(!source.CanResize))
            {
                EditorGUI.BeginChangeCheck();
                int size = EditorGUI.DelayedIntField(rect, source.Size);

                if (EditorGUI.EndChangeCheck())
                    property.Tree.Defer(() => source.Resize(Mathf.Max(0, size)));
            }

            EditorGUI.showMixedValue = oldMixedValue;
            EditorGUI.LabelField(rect, new GUIContent(string.Empty, "Array Size"));
        }

        // ================================================================
        // Body
        // ================================================================

        private void DrawBody(AbeProperty property, Source source, int id)
        {
            GUILayout.Space(Sizes.HeaderSpacing - Sizes.ControlMargin);

            Rect body = EditorGUILayout.BeginVertical();

            if (Event.current.type == EventType.Repaint)
            {
                _width = body.width;

                Rect box = body;
                box.yMin += Sizes.EmptyHeader;

                Defaults.DrawHeaderBackground(new Rect(body.x, body.y, body.width, Sizes.EmptyHeader));
                Defaults.boxBackground.Draw(box, false, false, false, false);
            }

            GUILayout.Space(Sizes.EmptyHeader + Sizes.TopPadding);

            IReadOnlyList<AbeProperty> elements = property.Children;

            if (source.Size == 0)
                DrawEmptyRow();
            else if (elements.Count == source.Size)
                DrawRows(property, elements, source, id, body);

            GUILayout.Space(Sizes.BottomPadding);
            EditorGUILayout.EndVertical();

            DrawFooter(property, source);
        }

        private static void DrawEmptyRow()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, Sizes.EmptyRow, GUILayout.ExpandWidth(true));
            rect.xMin += Sizes.Border + Sizes.Padding;
            rect.xMax -= Sizes.Border + Sizes.Padding;
            Defaults.DrawNoneElement(rect, false);
        }

        private void DrawRows(
            AbeProperty property,
            IReadOnlyList<AbeProperty> elements,
            Source source,
            int id,
            Rect body)
        {
            int first = 0;
            int count = elements.Count;

            if (count > MinPagedSize)
                DrawPages(elements.Count, out first, out count);

            SetRowCount(count);

            bool isTable = property.HasAttribute<TableListAttribute>() && !IsSingleLine(elements[first]);
            float columnWidth = isTable ? DrawTableHeader(elements[first]) : 0f;

            float oldLabelWidth = EditorGUIUtility.labelWidth;

            // Every row has its own space for foldout arrows.
            using (new AbeFoldoutMarginScope(true))
            {
                for (int i = 0; i < count; i++)
                {
                    // The dragged row comes last, so that it is on top of the others.
                    int row = GetRowToDraw(i, count);
                    AbeProperty element = elements[first + row];

                    if (_isDragging)
                        GUI.BeginClip(new Rect(0f, GetDragOffset(row), 100000f, 100000f));

                    EditorGUIUtility.labelWidth = GetLabelWidth(element, oldLabelWidth);
                    DrawRow(element, first + row, row, i == 0, id, isTable, columnWidth);

                    if (_isDragging)
                        GUI.EndClip();
                }
            }

            HandleEvents(property, elements, source, id, body, first, count);
        }

        private void DrawRow(
            AbeProperty element,
            int index,
            int row,
            bool isTopRow,
            int id,
            bool isTable,
            float columnWidth)
        {
            Rect rect = EditorGUILayout.BeginHorizontal(GUILayout.MinHeight(Sizes.Row));

            if (Event.current.type != EventType.Layout)
            {
                _rowHeights[row] = rect.height;

                if (isTopRow)
                    _rowsTop = rect.y;
            }

            if (Event.current.type == EventType.Repaint)
            {
                bool isSelected = _selection.Contains(index);
                bool isFocused = GUIUtility.keyboardControl == id;

                rect.xMin += Sizes.Border;
                rect.xMax -= Sizes.Border;

                Defaults.DrawElementBackground(rect, index, isSelected, isFocused, true);
                Defaults.DrawElementDraggingHandle(rect, index, isSelected, isFocused, true);
            }

            GUILayout.Space(Sizes.Border + Sizes.Handle);

            if (isTable)
            {
                DrawCells(element, columnWidth);
            }
            else
            {
                if (HasFoldout(element))
                    GUILayout.Space(Sizes.FoldoutSpace);

                // Controls bring their own margin of 2, rows only have 1.
                EditorGUILayout.BeginVertical();
                GUILayout.Space(Sizes.RowPadding - Sizes.ControlMargin);
                element.Draw(GetElementLabel(element, index));
                GUILayout.Space(Sizes.RowPadding);
                EditorGUILayout.EndVertical();
            }

            GUILayout.Space(Sizes.Border + Sizes.Padding);
            EditorGUILayout.EndHorizontal();
        }

        private void SetRowCount(int count)
        {
            if (_rowHeights.Count == count)
                return;

            // The list was changed from outside, so a running drag has lost its element.
            _isDragging = false;

            _rowHeights.Clear();
            _slideOffsets.Clear();

            for (int i = 0; i < count; i++)
            {
                _rowHeights.Add(Sizes.Row);
                _slideOffsets.Add(0f);
            }
        }

        // The same formula that Unity uses for elements.
        private float GetLabelWidth(AbeProperty element, float fallback)
        {
            if (_width <= 0f)
                return fallback;

            float width = _width - 2f * Sizes.Border - Sizes.Handle - Sizes.Padding;
            int depth = 0;

            if (HasFoldout(element))
                width -= Sizes.FoldoutSpace;

            for (AbeProperty current = element.Parent; current != null; current = current.Parent)
            {
                if (current.IsCollection)
                    depth++;
            }

            return Mathf.Max(40f, width * 0.45f - 20f - depth * 22f + (depth > 1 ? 7f : 0f));
        }

        // ================================================================
        // Element
        // ================================================================

        // The value of a first string or enum is more useful than "Element 3".
        private static GUIContent GetElementLabel(AbeProperty element, int index)
        {
            string text = element.IsCollection || IsSingleLine(element) ? null : GetFirstText(element);
            return new GUIContent(string.IsNullOrEmpty(text) ? "Element " + index : text);
        }

        private static string GetFirstText(AbeProperty element)
        {
            if (element.Children.Count == 0)
                return null;

            AbeProperty first = element.Children[0];

            if (first.IsGroup ||
                first.Kind == AbePropertyKind.Method ||
                first.ValueType != typeof(string) && !first.ValueType.IsEnum ||
                first.HasMixedValue)
            {
                return null;
            }

            return first.GetValue()?.ToString();
        }

        /// <summary>True for values that fit into one line, such as numbers and references.</summary>
        internal static bool IsSingleLine(AbeProperty property)
        {
            if (property.Kind == AbePropertyKind.Method)
                return true;

            // Do not look for children: strings and references have some inside of Unity.
            if (property.SerializedProperty != null)
            {
                SerializedPropertyType type = property.SerializedProperty.propertyType;

                return type != SerializedPropertyType.Generic &&
                       type != SerializedPropertyType.ManagedReference;
            }

            return property.GetValue() == null || AbeValueFieldRegistry.CanDraw(property.ValueType);
        }

        private static bool HasFoldout(AbeProperty element)
        {
            return !IsSingleLine(element) || element.HasAttribute<InlineEditorAttribute>();
        }

        // ================================================================
        // Pages
        // ================================================================

        private void DrawPages(int size, out int first, out int count)
        {
            int pageCount = (size + PageSize - 1) / PageSize;
            int page = Mathf.Clamp(_page, 0, pageCount - 1);

            first = page * PageSize;
            count = Mathf.Min(PageSize, size - first);

            // Changing the page modifies nothing, so it works for read-only lists too.
            bool oldEnabled = GUI.enabled;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(Sizes.Border + Sizes.Padding);

            GUI.enabled = page > 0;

            if (GUILayout.Button("<", EditorStyles.miniButtonLeft, GUILayout.Width(Sizes.ButtonWidth)))
                GoToPage(page - 1);

            GUI.enabled = page < pageCount - 1;

            if (GUILayout.Button(">", EditorStyles.miniButtonRight, GUILayout.Width(Sizes.ButtonWidth)))
                GoToPage(page + 1);

            GUI.enabled = oldEnabled;

            GUILayout.Label(first + " - " + (first + count - 1) + " / " + size, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void GoToPage(int page)
        {
            _page = page;

            // The - button must not remove an element that is not visible.
            _selection.Clear();
        }

        // ================================================================
        // Table
        // ================================================================

        private float DrawTableHeader(AbeProperty firstElement)
        {
            IReadOnlyList<AbeProperty> columns = firstElement.Children;
            int visible = Mathf.Max(1, columns.Count(column => !column.IsHiddenInInspector));

            float width = (_width > 0f ? _width : EditorGUIUtility.currentViewWidth * 0.8f)
                          - 2f * Sizes.Border - Sizes.Handle - Sizes.Padding;

            float columnWidth = Mathf.Max(20f, width / visible - 2f * Sizes.ControlMargin);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(Sizes.Border + Sizes.Handle);

            foreach (AbeProperty column in columns)
            {
                if (column.IsHiddenInInspector)
                    continue;

                GUILayout.Label(
                    column.Kind == AbePropertyKind.Method ? GUIContent.none : column.DefaultLabel,
                    EditorStyles.miniLabel,
                    GUILayout.Width(columnWidth));
            }

            EditorGUILayout.EndHorizontal();
            return columnWidth;
        }

        private static void DrawCells(AbeProperty element, float columnWidth)
        {
            // Arrows belong into the cell and not on top of the one to the left.
            using (new AbeFoldoutMarginScope(false))
            {
                // Unity calculates the minimum width of a control from the label and field
                // width. With the normal values, a narrow column would cover the next one.
                float oldFieldWidth = EditorGUIUtility.fieldWidth;
                EditorGUIUtility.fieldWidth = 10f;

                foreach (AbeProperty cell in element.Children)
                {
                    if (cell.IsHiddenInInspector)
                        continue;

                    // A cell that ShowIf hides keeps its place, so that the columns stay aligned.
                    EditorGUILayout.BeginVertical(GUILayout.Width(columnWidth));
                    GUILayout.Space(Sizes.RowPadding - Sizes.ControlMargin);

                    EditorGUIUtility.labelWidth = IsSingleLine(cell) ? 1f : columnWidth * 0.4f;
                    cell.Draw(cell.Kind == AbePropertyKind.Method ? null : GUIContent.none);

                    GUILayout.Space(Sizes.RowPadding);
                    EditorGUILayout.EndVertical();
                }

                EditorGUIUtility.fieldWidth = oldFieldWidth;
            }
        }

        // ================================================================
        // Footer
        // ================================================================

        private void DrawFooter(AbeProperty property, Source source)
        {
            Rect rect = GUILayoutUtility.GetRect(0f, Sizes.Footer, GUILayout.ExpandWidth(true));

            float right = rect.xMax - Sizes.FooterMargin;
            float left = right - 2f * (Sizes.FooterPadding + Sizes.ButtonWidth);

            Rect background = new Rect(left, rect.y, right - left, rect.height);
            Rect add = new Rect(left + Sizes.FooterPadding, rect.y, Sizes.ButtonWidth, Sizes.ButtonHeight);
            Rect remove = new Rect(add.xMax, rect.y, Sizes.ButtonWidth, Sizes.ButtonHeight);

            if (Event.current.type == EventType.Repaint)
                Defaults.footerBackground.Draw(background, false, false, false, false);

            using (new EditorGUI.DisabledScope(!source.CanResize))
            {
                if (GUI.Button(add, Defaults.iconToolbarPlus, Defaults.preButton))
                    Add(property, source);
            }

            using (new EditorGUI.DisabledScope(!source.CanResize || source.Size == 0))
            {
                if (GUI.Button(remove, Defaults.iconToolbarMinus, Defaults.preButton))
                    RemoveSelected(property, source);
            }
        }

        private void Add(AbeProperty property, Source source)
        {
            property.Tree.Defer(() =>
            {
                source.Resize(source.Size + 1);
                _page = source.Size / PageSize;
                Select(source.Size, false, false);
            });
        }

        // Without a selection this removes the last element, like in Unity.
        private void RemoveSelected(AbeProperty property, Source source)
        {
            property.Tree.Defer(() =>
            {
                int size = source.Size;

                int[] indices = _selection.Count == 0
                    ? new[] { size - 1 }
                    : _selection.Where(index => index < size).OrderByDescending(index => index).ToArray();

                foreach (int index in indices)
                {
                    if (index < size - 1)
                        source.Move(index, size - 1);

                    size--;
                    source.Resize(size);
                }

                bool hadSelection = _selection.Count > 0;
                _selection.Clear();

                if (hadSelection && size > 0 && indices.Length > 0)
                    _selection.Add(Mathf.Min(indices.Last(), size - 1));
            });
        }

        // ================================================================
        // Selection
        // ================================================================

        private void Select(int index, bool toggle, bool range)
        {
            if (toggle)
            {
                if (!_selection.Remove(index))
                    _selection.Add(index);

                return;
            }

            if (range && _selection.Count > 0)
            {
                int start = _selection[0];
                _selection.Clear();

                for (int i = start; i != index; i += Math.Sign(index - start))
                    _selection.Add(i);

                _selection.Add(index);
                return;
            }

            _selection.Clear();
            _selection.Add(index);
        }

        private void HandleEvents(
            AbeProperty property,
            IReadOnlyList<AbeProperty> elements,
            Source source,
            int id,
            Rect body,
            int first,
            int count)
        {
            Event e = Event.current;

            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    int row = body.Contains(e.mousePosition) ? GetRowAt(e.mousePosition.y) : -1;

                    if (e.button != 0 || row < 0)
                        return;

                    // Ends typing in a text field.
                    EditorGUIUtility.editingTextField = false;
                    GUIUtility.hotControl = id;
                    GUIUtility.keyboardControl = id;

                    Select(first + row, EditorGUI.actionKey, e.shift);
                    _draggedRow = row;
                    _grabOffset = e.mousePosition.y - GetRowTop(row);
                    e.Use();
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id)
                        return;

                    if (!_isDragging)
                        StartDrag();

                    UpdateDrag(e.mousePosition.y);
                    e.Use();
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id)
                        return;

                    if (_isDragging && _dropRow != _draggedRow)
                    {
                        int from = first + _draggedRow;
                        int to = first + _dropRow;

                        property.Tree.Defer(() => source.Move(from, to));
                        Select(to, false, false);
                    }

                    EndDrag();
                    e.Use();
                    break;

                case EventType.KeyDown:
                    if (GUIUtility.keyboardControl == id && HandleKey(property, elements, source, id, first, count, e))
                        e.Use();

                    break;

                case EventType.Repaint:
                    if (_isDragging && UpdateSlide())
                        HandleUtility.Repaint();

                    break;
            }
        }

        private bool HandleKey(
            AbeProperty property,
            IReadOnlyList<AbeProperty> elements,
            Source source,
            int id,
            int first,
            int count,
            Event e)
        {
            int active = _selection.Count > 0 ? _selection[_selection.Count - 1] : first + count - 1;

            switch (e.keyCode)
            {
                case KeyCode.Escape:
                    if (GUIUtility.hotControl != id)
                        return false;

                    EndDrag();
                    return true;

                case KeyCode.UpArrow:
                    Select(Mathf.Max(first, active - 1), false, e.shift);
                    return true;

                case KeyCode.DownArrow:
                    Select(Mathf.Min(first + count - 1, active + 1), false, e.shift);
                    return true;

                case KeyCode.LeftArrow:
                case KeyCode.RightArrow:
                    foreach (int index in _selection)
                    {
                        SerializedProperty element = elements[index].SerializedProperty;

                        if (element != null)
                            element.isExpanded = e.keyCode == KeyCode.RightArrow;
                    }

                    return true;

                case KeyCode.Delete:
                case KeyCode.Backspace when e.command:
                    if (!source.CanResize || _selection.Count == 0)
                        return false;

                    RemoveSelected(property, source);
                    return true;

                default:
                    return false;
            }
        }

        // ================================================================
        // Drag
        //
        // While dragging, the dragged row is laid out below all others. The other rows are
        // therefore packed without a gap, and the rows after the drop position are moved down
        // to make room.
        // ================================================================

        private void StartDrag()
        {
            _isDragging = true;

            // Start with the positions from before the drag.
            for (int i = 0; i < _slideOffsets.Count; i++)
                _slideOffsets[i] = i > _draggedRow ? _rowHeights[_draggedRow] : 0f;
        }

        private void UpdateDrag(float mouseY)
        {
            float height = _rowHeights[_draggedRow];

            _draggedTop = Mathf.Clamp(
                mouseY - _grabOffset,
                _rowsTop,
                _rowsTop + _rowHeights.Sum() - height);

            _dropRow = GetDropRow(_rowHeights, _draggedRow, _draggedTop - _rowsTop);
        }

        private void EndDrag()
        {
            _isDragging = false;
            GUIUtility.hotControl = 0;
        }

        private int GetRowToDraw(int position, int count)
        {
            if (!_isDragging || position < _draggedRow)
                return position;

            return position == count - 1 ? _draggedRow : position + 1;
        }

        private float GetDragOffset(int row)
        {
            if (row != _draggedRow)
                return _slideOffsets[row];

            float layoutTop = _rowsTop + _rowHeights.Sum() - _rowHeights[_draggedRow];
            return _draggedTop - layoutTop;
        }

        /// <summary>Moves the rows a bit closer to where they belong. True while they move.</summary>
        private bool UpdateSlide()
        {
            bool isMoving = false;

            for (int i = 0; i < _slideOffsets.Count; i++)
            {
                if (i == _draggedRow)
                    continue;

                int position = i > _draggedRow ? i - 1 : i;
                float target = position >= _dropRow ? _rowHeights[_draggedRow] : 0f;

                if (Mathf.Abs(target - _slideOffsets[i]) <= Sizes.SlideSnap)
                {
                    _slideOffsets[i] = target;
                    continue;
                }

                _slideOffsets[i] = Mathf.Lerp(_slideOffsets[i], target, Sizes.SlideSpeed);
                isMoving = true;
            }

            return isMoving;
        }

        /// <summary>
        /// Returns the index that the dragged row gets when it is dropped. It passes another
        /// row as soon as it covers half of it.
        /// </summary>
        /// <param name="draggedTop">Relative to the first row.</param>
        internal static int GetDropRow(IReadOnlyList<float> heights, int dragged, float draggedTop)
        {
            int result = 0;
            float top = 0f;

            for (int i = 0; i < heights.Count; i++)
            {
                if (i == dragged)
                    continue;

                if (draggedTop > top + heights[i] * 0.5f)
                    result++;

                top += heights[i];
            }

            return result;
        }

        private float GetRowTop(int row)
        {
            return _rowsTop + _rowHeights.Take(row).Sum();
        }

        private int GetRowAt(float y)
        {
            float top = _rowsTop;

            for (int i = 0; i < _rowHeights.Count; i++)
            {
                if (y >= top && y < top + _rowHeights[i])
                    return i;

                top += _rowHeights[i];
            }

            return -1;
        }
    }
}
