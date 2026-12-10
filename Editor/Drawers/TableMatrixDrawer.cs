#if UNITY_EDITOR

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
            object value = property.ValueEntry.GetValue();

            if (value is not bool[,] matrix)
            {
                EditorGUILayout.HelpBox(
                    $"{property.Name} requires a bool[,].",
                    MessageType.Error);

                return;
            }

            int width = matrix.GetLength(0);
            int height = matrix.GetLength(1);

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

            bool changed = false;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Rect cellRect = new Rect(
                        matrixRect.x + x * CellStep,
                        matrixRect.y + y * CellStep,
                        CellSize,
                        CellSize);

                    bool oldValue = matrix[x, y];
                    bool newValue = DrawElement(property, attribute, cellRect, oldValue);

                    if (newValue != oldValue)
                    {
                        matrix[x, y] = newValue;
                        changed = true;
                    }
                }
            }

            if (changed)
                property.ValueEntry.SetValue(matrix);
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
                MethodInfo method =
                    AbeReflectionUtility.GetMethod(
                        property.Tree.Target,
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
                                    : property.Tree.Target,
                                new object[] { rect, value });

                        if (returned is bool boolValue)
                            result = boolValue;

                        return result;
                    }
                }
            }

            if (Event.current.type == EventType.MouseDown &&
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