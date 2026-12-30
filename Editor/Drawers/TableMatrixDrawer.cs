#if UNITY_EDITOR

using System;
using System.Reflection;
using AbeAttributes;
using UnityEditor;
using UnityEngine;

#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013 // Property or event is not cleaned up
#pragma warning disable UAL0010 // Class is not cleaned up

#endif
namespace AbeAttributes.Editor
{
    public sealed class TableMatrixDrawer
        : AbeAttributeDrawer<TableMatrixAttribute>
    {
        private const float CellSize = 24f;
        private const float CellSpacing = 1f;
        private const float CellStep = CellSize + CellSpacing;

        // 轴标题（X / Y）
        private const float TitleWidth = 24f;
        private const float TitleHeight = 16f;

        // 序号（1..N）
        private const float IndexWidth = 20f;
        private const float IndexHeight = 16f;

        private static GUIStyle _titleStyle;
        private static GUIStyle TitleStyle =>
            _titleStyle ??= new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter
            };

        private static GUIStyle _indexStyle;
        private static GUIStyle IndexStyle =>
            _indexStyle ??= new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 9,
                normal =
                {
                    textColor = new Color(0.7f, 0.7f, 0.7f)
                }
            };

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            TableMatrixAttribute attribute)
        {
            AbeEditorGUI.DrawDecorators(property);

            object value = property.GetValue();

            if (value is SerializableMatrix<bool> && property.SerializedProperty != null)
            {
                DrawSerialized(property, label, attribute);
                return;
            }

            if (value is SerializableMatrix<bool> grid)
            {
                EditorGUILayout.LabelField(label);

                DrawCells(property, attribute, grid.Width, grid.Height, (x, y) => grid[x, y], (x, y, cell) =>
                {
                    Undo.RecordObjects(property.Tree.Targets, "Change " + property.Name);
                    grid[x, y] = cell;
                    property.SetValue(grid);
                });

                return;
            }

            if (value is bool[,] matrix)
            {
                EditorGUILayout.LabelField(label);

                // Classes that save the array on their own do not need the hint.
                if (!Application.isPlaying && !(property.Tree.Target is ISerializationCallbackReceiver))
                {
                    EditorGUILayout.HelpBox(
                        "Unity does not save bool[,]. Use SerializableMatrix<bool> to keep the values.",
                        MessageType.Info);
                }

                DrawCells(property, attribute, matrix.GetLength(0), matrix.GetLength(1), (x, y) => matrix[x, y], (x, y, cell) =>
                {
                    matrix[x, y] = cell;
                    property.SetValue(matrix);
                });

                return;
            }

            EditorGUILayout.HelpBox(
                $"{property.Name} requires a SerializableMatrix<bool> or a bool[,] that is not null.",
                MessageType.Error);
        }

        // Goes through SerializedProperty, so undo, prefab overrides and saving work as for
        // any other field.
        private void DrawSerialized(
            AbeProperty property,
            GUIContent label,
            TableMatrixAttribute attribute)
        {
            SerializedProperty widthProperty = property.SerializedProperty.FindPropertyRelative("width");
            SerializedProperty heightProperty = property.SerializedProperty.FindPropertyRelative("height");
            SerializedProperty cells = property.SerializedProperty.FindPropertyRelative("cells");

            Rect rect = EditorGUILayout.GetControlRect();
            GUIContent propertyLabel = EditorGUI.BeginProperty(rect, label, property.SerializedProperty);
            Rect fieldRect = EditorGUI.PrefixLabel(rect, propertyLabel);

            int width = widthProperty.intValue;
            int height = heightProperty.intValue;

            int oldIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            EditorGUI.BeginChangeCheck();
            Rect half = new Rect(fieldRect.x, fieldRect.y, (fieldRect.width - 4f) * 0.5f, fieldRect.height);
            int newWidth = Mathf.Max(0, EditorGUI.DelayedIntField(half, width));
            half.x = half.xMax + 4f;
            int newHeight = Mathf.Max(0, EditorGUI.DelayedIntField(half, height));

            if (EditorGUI.EndChangeCheck())
                property.Tree.Defer(() => Resize(widthProperty, heightProperty, cells, newWidth, newHeight));

            EditorGUI.indentLevel = oldIndent;
            EditorGUI.EndProperty();

            // Selected objects with different sizes have no common grid to show.
            if (widthProperty.hasMultipleDifferentValues || heightProperty.hasMultipleDifferentValues)
            {
                EditorGUILayout.HelpBox("The selected objects have grids of different sizes.", MessageType.Info);
                return;
            }

            if (cells.arraySize != width * height)
            {
                EditorGUILayout.HelpBox("The grid data does not match its size. Set the size again.", MessageType.Warning);
                return;
            }

            DrawCells(
                property,
                attribute,
                width,
                height,
                (x, y) => cells.GetArrayElementAtIndex(y * width + x).boolValue,
                (x, y, cell) => cells.GetArrayElementAtIndex(y * width + x).boolValue = cell);
        }

        private static void Resize(
            SerializedProperty widthProperty,
            SerializedProperty heightProperty,
            SerializedProperty cells,
            int newWidth,
            int newHeight)
        {
            int width = widthProperty.intValue;
            int height = heightProperty.intValue;
            bool isValid = cells.arraySize == width * height;
            bool[] resized = new bool[newWidth * newHeight];

            for (int y = 0; isValid && y < Mathf.Min(height, newHeight); y++)
            {
                for (int x = 0; x < Mathf.Min(width, newWidth); x++)
                    resized[y * newWidth + x] = cells.GetArrayElementAtIndex(y * width + x).boolValue;
            }

            widthProperty.intValue = newWidth;
            heightProperty.intValue = newHeight;
            cells.arraySize = resized.Length;

            for (int i = 0; i < resized.Length; i++)
                cells.GetArrayElementAtIndex(i).boolValue = resized[i];
        }

        private void DrawCells(
            AbeProperty property,
            TableMatrixAttribute attribute,
            int width,
            int height,
            Func<int, int, bool> getCell,
            Action<int, int, bool> setCell)
        {
            if (width <= 0 || height <= 0)
                return;

            bool hasX = !string.IsNullOrEmpty(attribute.HorizontalTitle);
            bool hasY = !string.IsNullOrEmpty(attribute.VerticalTitle);

            float titleH = hasX ? TitleHeight : 0f;
            float titleW = hasY ? TitleWidth : 0f;

            float matrixW = width * CellStep;
            float matrixH = height * CellStep;

            float totalW = titleW + IndexWidth + matrixW;
            float totalH = titleH + IndexHeight + matrixH;

            GUILayout.Space(2);

            Rect rect = EditorGUILayout.GetControlRect(false, totalH);

            // 整体水平居中（不想居中就把 offsetX 设为 0）
            float offsetX = Mathf.Max(0f, (rect.width - totalW) * 0.5f);
            float originX = rect.x + offsetX;

            Rect matrixRect = new Rect(
                originX + titleW + IndexWidth,
                rect.y + titleH + IndexHeight,
                matrixW,
                matrixH);

            // X 标题：与矩阵同宽，居中
            if (hasX)
            {
                GUI.Label(
                    new Rect(matrixRect.x, rect.y, matrixW, TitleHeight),
                    attribute.HorizontalTitle,
                    TitleStyle);
            }

            // Y 标题：与矩阵同高，垂直居中
            if (hasY)
            {
                GUI.Label(
                    new Rect(originX, matrixRect.y, TitleWidth, matrixH),
                    attribute.VerticalTitle,
                    TitleStyle);
            }

            // X 序号：1 .. width
            for (int x = 0; x < width; x++)
            {
                GUI.Label(
                    new Rect(
                        matrixRect.x + x * CellStep,
                        rect.y + titleH,
                        CellSize,
                        IndexHeight),
                    (x + 1).ToString(),
                    IndexStyle);
            }

            // Y 序号：1 .. height
            for (int y = 0; y < height; y++)
            {
                GUI.Label(
                    new Rect(
                        originX + titleW,
                        matrixRect.y + y * CellStep,
                        IndexWidth,
                        CellSize),
                    (y + 1).ToString(),
                    IndexStyle);
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Rect cellRect = new Rect(
                        matrixRect.x + x * CellStep,
                        matrixRect.y + y * CellStep,
                        CellSize,
                        CellSize);

                    bool oldValue = getCell(x, y);
                    bool newValue = DrawElement(property, attribute, cellRect, oldValue);

                    if (newValue != oldValue)
                        setCell(x, y, newValue);
                }
            }
        }

        private bool DrawElement(
            AbeProperty property,
            TableMatrixAttribute attribute,
            Rect rect,
            bool value)
        {
            bool result = value;

            string methodName = attribute.DrawElementMethod;

            if (!string.IsNullOrEmpty(methodName))
            {
                object owner =
                    property.OwnerObject ?? property.Tree.Target;

                MethodInfo method =
                    AbeReflectionUtility.GetMethod(
                        owner,
                        methodName);

                if (method != null)
                {
                    ParameterInfo[] parameters = method.GetParameters();

                    if (parameters.Length == 2 &&
                        parameters[0].ParameterType == typeof(Rect) &&
                        parameters[1].ParameterType == typeof(bool) &&
                        method.ReturnType == typeof(bool))
                    {
                        object returned =
                            method.Invoke(
                                method.IsStatic
                                    ? null
                                    : owner,
                                new object[] { rect, value });

                        if (returned is bool boolValue)
                            result = boolValue;

                        return result;
                    }
                }
            }

            if (GUI.enabled &&
                Event.current.type == EventType.MouseDown &&
                Event.current.button == 0 &&
                rect.Contains(Event.current.mousePosition))
            {
                result = !result;

                GUI.changed = true;

                Event.current.Use();
            }

            EditorGUI.DrawRect(
                rect,
                result
                    ? new Color(0.1f, 0.8f, 0.2f)
                    : new Color(0f, 0f, 0f, 0.5f));

            return result;
        }
    }
}

#pragma warning restore UAL0013 // Property or event is not cleaned up
#pragma warning restore UAL0010 // Class is not cleaned up
#endif