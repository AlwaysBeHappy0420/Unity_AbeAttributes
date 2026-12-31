using System;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class ProgressBarPropertyDrawer
        : AbeAttributeDrawer<ProgressBarAttribute>
    {
        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            ProgressBarAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(
                    property,
                    label);

                return;
            }

            Type valueType =
                property.Info.ValueType;

            if (valueType != typeof(int) &&
                valueType != typeof(float))
            {
                AbeEditorGUI.HelpBox_Layout(
                    $"Field {property.Name} is not a number",
                    MessageType.Warning,
                    context: property.Tree.Target);

                return;
            }

            object value =
                property.ValueEntry.GetValue();

            object maxValue =
                GetMaxValue(
                    property,
                    attribute);

            if (maxValue == null ||
                !IsNumber(maxValue))
            {
                AbeEditorGUI.HelpBox_Layout(
                    $"The provided dynamic max value for " +
                    $"the progress bar is not correct. " +
                    $"Please check if the " +
                    $"'{attribute.MaxValueName}' " +
                    $"is correct, or the return type is float/int",
                    MessageType.Warning,
                    context: property.Tree.Target);

                return;
            }

            float currentValue =
                CastToFloat(value);

            float max =
                CastToFloat(maxValue);

            if (Mathf.Approximately(max, 0f))
            {
                max = 1f;
            }

            float fillPercentage =
                currentValue / max;

            string valueFormatted =
                valueType == typeof(int)
                    ? ((int)currentValue).ToString()
                    : currentValue.ToString("0.00");

            string barLabel =
                (!string.IsNullOrEmpty(attribute.Name)
                    ? "[" + attribute.Name + "] "
                    : "")
                + valueFormatted
                + "/"
                + maxValue;

            using var scope =
                new AbePropertyScope(
                    property,
                    label);

            Rect rect =
                EditorGUILayout.GetControlRect();

            float indentLength =
                AbeEditorGUI.GetIndentLength(
                    rect);

            Rect barRect =
                new Rect(
                    rect.x + indentLength,
                    rect.y,
                    rect.width - indentLength,
                    EditorGUIUtility.singleLineHeight);

            HandleInput(
                barRect,
                property,
                max);

            DrawBar(
                barRect,
                Mathf.Clamp01(fillPercentage),
                barLabel,
                attribute.Color);
        }

        private void HandleInput(
            Rect rect,
            AbeProperty property,
            float maxValue)
        {
            bool changed = false;

            const float minValue = 0f;

            object rawValue =
                property.ValueEntry.GetValue();

            float value =
                CastToFloat(rawValue);

            int controlId =
                GUIUtility.GetControlID(
                    FocusType.Keyboard);

            // The bar handles the mouse itself, so ReadOnly and EnableIf have to be
            // checked here.
            if (!GUI.enabled ||
                !property.CanWrite)
            {
                return;
            }

            Event currentEvent =
                Event.current;

            bool mouseDown =
                currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 &&
                rect.Contains(
                    currentEvent.mousePosition);

            bool mouseDrag =
                GUIUtility.hotControl == controlId &&
                (currentEvent.type == EventType.MouseMove ||
                 currentEvent.type == EventType.MouseDrag);

            if (mouseDown || mouseDrag)
            {
                GUIUtility.hotControl =
                    controlId;

                float normalized =
                    Mathf.Clamp01(
                        (currentEvent.mousePosition.x
                         - rect.xMin)
                        / rect.width);

                value =
                    minValue
                    + (maxValue - minValue)
                    * normalized;

                changed = true;
            }
            else if (
                GUIUtility.hotControl == controlId &&
                currentEvent.rawType == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
            }

            if (!changed)
            {
                return;
            }

            value =
                Mathf.Clamp(
                    value,
                    minValue,
                    maxValue);

            if (property.Info.ValueType == typeof(int))
            {
                property.ValueEntry.SetValue(
                    Mathf.RoundToInt(value));
            }
            else
            {
                property.ValueEntry.SetValue(
                    value);
            }

            GUI.changed = true;

            currentEvent.Use();
        }

        private object GetMaxValue(
            AbeProperty property,
            ProgressBarAttribute attribute)
        {
            if (string.IsNullOrEmpty(
                    attribute.MaxValueName))
            {
                return attribute.MaxValue;
            }

            return AbeMemberResolver.TryReadUpwards(
                property,
                attribute.MaxValueName,
                out object value,
                out _)
                ? value
                : null;
        }

        private static void DrawBar(
            Rect rect,
            float fillPercent,
            string label,
            EColor color)
        {
            // Unity's own bar is blue and cannot be tinted.
            if (color == EColor.Blue)
            {
                EditorGUI.ProgressBar(
                    rect,
                    fillPercent,
                    label);

                return;
            }

            // Other colors get the same background and text.
            EditorGUI.ProgressBar(
                rect,
                0f,
                string.Empty);

            if (Event.current.type !=
                EventType.Repaint)
            {
                return;
            }

            const float border = 1f;

            EditorGUI.DrawRect(
                new Rect(
                    rect.x + border,
                    rect.y + border,
                    (rect.width - 2f * border) * fillPercent,
                    rect.height - 2f * border),
                color.GetColor());

            GUI.Label(
                rect,
                label,
                "ProgressBarText");
        }

        private bool IsNumber(
            object value)
        {
            return
                value is int ||
                value is float;
        }

        private float CastToFloat(
            object value)
        {
            if (value is int intValue)
            {
                return intValue;
            }

            if (value is float floatValue)
            {
                return floatValue;
            }

            return 0f;
        }
    }
}