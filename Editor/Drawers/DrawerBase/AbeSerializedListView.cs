using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Draws a serialized list whose elements go through Abe. Elements can be moved with the
    /// handle on the left and removed with the button on the right.
    /// </summary>
    internal sealed class AbeSerializedListView
    {
        private const float HandleWidth = 16f;
        private const float RemoveWidth = 20f;
        private const float SizeWidth = 48f;
        private const float FoldoutPadding = 12f;

        private static readonly int HandleHash = "AbeSerializedListHandle".GetHashCode();

        private readonly List<Rect> _rows = new List<Rect>();

        private int _dragged = -1;
        private int _dropSlot = -1;

        public void Draw(AbeProperty property, GUIContent label)
        {
            SerializedProperty list = property.SerializedProperty;

            AbeEditorGUI.DrawDecorators(property);

            // The box ignores the indent level, so move it by hand and start again at 0.
            int oldIndent = EditorGUI.indentLevel;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(oldIndent * AbeEditorGUI.IndentLength);
            AbeCollectionDrawer.BeginCollectionBox(AbeCollectionDrawer.GetListDepth(property));
            EditorGUI.indentLevel = 0;

            bool expanded = list.isExpanded;
            DrawHeader(property, list, label);

            if (expanded)
            {
                DrawElements(property, list);
                DrawAddButton(property, list);
            }

            EditorGUI.indentLevel = oldIndent;
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ================================================================
        // Header
        // ================================================================

        private static void DrawHeader(AbeProperty property, SerializedProperty list, GUIContent label)
        {
            SerializedProperty size = list.FindPropertyRelative("Array.size");
            Rect rect = EditorGUILayout.GetControlRect();

            Rect sizeRect = new Rect(rect.xMax - SizeWidth, rect.y, SizeWidth, rect.height);
            Rect foldoutRect = new Rect(
                rect.x + FoldoutPadding,
                rect.y,
                rect.width - FoldoutPadding - SizeWidth - 4f,
                rect.height);

            AbeCollectionDrawer.HandleMultiObjectDrop(property, list, foldoutRect);

            GUIContent listLabel = EditorGUI.BeginProperty(foldoutRect, label, list);
            list.isExpanded = AbeEditorGUI.Foldout(foldoutRect, list.isExpanded, listLabel);
            EditorGUI.EndProperty();

            bool oldMixedValue = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = size != null && size.hasMultipleDifferentValues;

            EditorGUI.BeginChangeCheck();
            int newSize = EditorGUI.DelayedIntField(sizeRect, list.arraySize);

            if (EditorGUI.EndChangeCheck())
                Change(property, () => list.arraySize = Mathf.Max(0, newSize));

            EditorGUI.showMixedValue = oldMixedValue;
        }

        // ================================================================
        // Elements
        // ================================================================

        private void DrawElements(AbeProperty property, SerializedProperty list)
        {
            IReadOnlyList<AbeProperty> children = property.Children;

            while (_rows.Count < children.Count)
                _rows.Add(default);

            if (_rows.Count > children.Count)
                _rows.RemoveRange(children.Count, _rows.Count - children.Count);

            for (int i = 0; i < children.Count; i++)
                DrawElement(property, list, children[i], i);

            if (Event.current.type == EventType.Repaint && _dragged >= 0 && _dropSlot >= 0)
                DrawDropLine();
        }

        private void DrawElement(AbeProperty property, SerializedProperty list, AbeProperty child, int index)
        {
            Rect row = EditorGUILayout.BeginHorizontal();

            // The Layout event does not know the position yet.
            if (Event.current.type == EventType.Repaint)
                _rows[index] = row;

            Rect handle = GUILayoutUtility.GetRect(
                HandleWidth,
                EditorGUIUtility.singleLineHeight,
                GUILayout.Width(HandleWidth));

            handle.height = Mathf.Max(row.height, handle.height);
            HandleDrag(property, list, handle, index);

            EditorGUILayout.BeginVertical();

            // Foldout arrows are drawn to the left of the label and need the space.
            bool hasFoldout = child.IsCollection || child.SerializedProperty.hasVisibleChildren;
            EditorGUI.indentLevel = hasFoldout && !child.IsCollection ? 1 : 0;
            child.Draw();
            EditorGUI.indentLevel = 0;

            EditorGUILayout.EndVertical();

            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(RemoveWidth)))
                Change(property, () => Remove(list, index));

            EditorGUILayout.EndHorizontal();
        }

        private static void DrawAddButton(AbeProperty property, SerializedProperty list)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("+", EditorStyles.miniButton, GUILayout.Width(RemoveWidth * 2f)))
                Change(property, () => list.arraySize++);

            EditorGUILayout.EndHorizontal();
        }

        // ================================================================
        // Drag
        // ================================================================

        private void HandleDrag(AbeProperty property, SerializedProperty list, Rect handle, int index)
        {
            int id = GUIUtility.GetControlID(HandleHash, FocusType.Passive, handle);
            Event e = Event.current;

            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !GUI.enabled || !handle.Contains(e.mousePosition))
                        return;

                    GUIUtility.hotControl = id;
                    GUIUtility.keyboardControl = 0;
                    _dragged = index;
                    _dropSlot = index;
                    e.Use();
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id)
                        return;

                    _dropSlot = GetDropSlot(_rows, e.mousePosition.y);
                    e.Use();
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id)
                        return;

                    int from = _dragged;
                    int to = GetTargetIndex(from, _dropSlot);
                    EndDrag();
                    e.Use();

                    if (from != to)
                        Change(property, () => Move(list, from, to));

                    break;

                case EventType.KeyDown:
                    if (GUIUtility.hotControl != id || e.keyCode != KeyCode.Escape)
                        return;

                    EndDrag();
                    e.Use();
                    break;

                case EventType.Repaint:
                    EditorGUIUtility.AddCursorRect(handle, MouseCursor.Pan);
                    DrawHandle(handle);
                    break;
            }
        }

        private void EndDrag()
        {
            GUIUtility.hotControl = 0;
            _dragged = -1;
            _dropSlot = -1;
        }

        /// <summary>
        /// Returns the gap between rows under the mouse: 0 is above the first row and
        /// rows.Count is below the last one.
        /// </summary>
        internal static int GetDropSlot(IReadOnlyList<Rect> rows, float mouseY)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (mouseY < rows[i].center.y)
                    return i;
            }

            return rows.Count;
        }

        /// <summary>
        /// Converts a gap to the index after the move. Taking the element out moves all
        /// later elements up by one.
        /// </summary>
        internal static int GetTargetIndex(int from, int slot)
        {
            return slot > from ? slot - 1 : slot;
        }

        private static void DrawHandle(Rect handle)
        {
            Color color = EditorGUIUtility.isProSkin
                ? new Color(1f, 1f, 1f, 0.35f)
                : new Color(0f, 0f, 0f, 0.35f);

            float y = handle.y + EditorGUIUtility.singleLineHeight * 0.5f;

            for (int i = -1; i <= 1; i++)
                EditorGUI.DrawRect(new Rect(handle.x + 2f, y + i * 3f, HandleWidth - 6f, 1f), color);
        }

        private void DrawDropLine()
        {
            float y = _dropSlot < _rows.Count
                ? _rows[_dropSlot].yMin
                : _rows[_rows.Count - 1].yMax;

            EditorGUI.DrawRect(
                new Rect(_rows[0].x, y - 1f, _rows[0].width, 2f),
                new Color(0.24f, 0.49f, 0.91f));
        }

        // ================================================================
        // Changes
        // ================================================================

        private static void Change(AbeProperty property, System.Action action)
        {
            property.Tree.Defer(() =>
            {
                action();
                property.Tree.NotifyChanged(property, false);
            });
        }

        internal static void Remove(SerializedProperty list, int index)
        {
            int oldSize = list.arraySize;

            if (index >= oldSize)
                return;

            list.DeleteArrayElementAtIndex(index);

            // Older Unity versions only clear an object reference with the first call.
            if (list.arraySize == oldSize)
                list.DeleteArrayElementAtIndex(index);
        }

        internal static void Move(SerializedProperty list, int from, int to)
        {
            // Unity stores the foldout state by index. Move it along with the elements.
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
    }
}
