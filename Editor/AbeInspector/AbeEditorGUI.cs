#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public static class AbeEditorGUI
    {
        public const float IndentLength = 15.0f;
        public const float HorizontalSpacing = 2.0f;

        // ================================================================
        // Indent
        // ================================================================

        public static float GetIndentLength(
            Rect sourceRect)
        {
            Rect indentRect =
                EditorGUI.IndentedRect(
                    sourceRect);

            return
                indentRect.x
                - sourceRect.x;
        }

        // ================================================================
        // Box Group
        // ================================================================

        public static void BeginBoxGroup_Layout(
            string label = "")
        {
            EditorGUILayout.BeginVertical(
                EditorStyles.helpBox);

            if (!string.IsNullOrEmpty(label))
            {
                EditorGUILayout.LabelField(
                    label,
                    EditorStyles.boldLabel);
            }
        }

        public static void EndBoxGroup_Layout()
        {
            EditorGUILayout.EndVertical();
        }

        // ================================================================
        // Horizontal Line
        // ================================================================

        public static void HorizontalLine(
            Rect rect,
            float height,
            Color color)
        {
            rect.height = height;

            EditorGUI.DrawRect(
                rect,
                color);
        }

        // ================================================================
        // Foldout
        // ================================================================

        /// <summary>
        /// A foldout that also opens when the property is disabled, for example by
        /// ReadOnly. Reading a value is always allowed.
        /// </summary>
        public static bool Foldout(
            Rect rect,
            bool expanded,
            GUIContent label,
            GUIStyle style = null)
        {
            bool oldEnabled =
                GUI.enabled;

            GUI.enabled = true;

            // Unity cuts the foldout off at the label width, which leaves half of a header
            // without background.
            float oldLabelWidth =
                EditorGUIUtility.labelWidth;

            EditorGUIUtility.labelWidth =
                rect.width + GetFoldoutMargin();

            bool result =
                EditorGUI.Foldout(
                    rect,
                    expanded,
                    label,
                    true,
                    style ?? EditorStyles.foldout);

            EditorGUIUtility.labelWidth =
                oldLabelWidth;

            GUI.enabled =
                oldEnabled;

            return result;
        }

        /// <summary>
        /// The header that Unity draws for lists and component sections. Like
        /// <see cref="Foldout"/>, it also opens when the property is disabled.
        /// </summary>
        public static bool FoldoutHeader(
            Rect rect,
            bool expanded,
            GUIContent label)
        {
            bool oldEnabled =
                GUI.enabled;

            GUI.enabled = true;

            bool result =
                EditorGUI.BeginFoldoutHeaderGroup(
                    rect,
                    expanded,
                    label);

            // Unity does not allow headers inside of an open header group. Ended right away,
            // it is only a header and can be nested.
            EditorGUI.EndFoldoutHeaderGroup();

            GUI.enabled =
                oldEnabled;

            return result;
        }

        // How far Unity moves foldouts to the left of their rect.
        private static float GetFoldoutMargin()
        {
            return EditorGUIUtility.hierarchyMode
                ? EditorStyles.foldout.padding.left
                  - EditorStyles.label.padding.left
                : 0f;
        }

        // ================================================================
        // Decorators
        // ================================================================

        /// <summary>
        /// Draws the [Header] and [Space] of a member. Unity only draws them inside of
        /// PropertyField, so drawers with their own controls have to ask for them.
        /// <see cref="AbePropertyScope"/> does this for you.
        /// </summary>
        public static void DrawDecorators(
            AbeProperty property)
        {
            IReadOnlyList<PropertyAttribute> decorators =
                property.Decorators;

            for (int i = 0;
                 i < decorators.Count;
                 i++)
            {
                if (decorators[i] is HeaderAttribute header)
                {
                    EditorGUILayout.Space(
                        EditorGUIUtility.singleLineHeight * 0.5f);

                    EditorGUILayout.LabelField(
                        header.header,
                        EditorStyles.boldLabel);
                }
                else if (decorators[i] is SpaceAttribute space)
                {
                    EditorGUILayout.Space(
                        space.height);
                }
            }
        }

        // ================================================================
        // Messages
        // ================================================================

        public static void DrawMessages(
            IReadOnlyList<AbeMessage> messages)
        {
            for (int i = 0;
                 i < messages.Count;
                 i++)
            {
                EditorGUILayout.HelpBox(
                    messages[i].Text,
                    messages[i].Type);
            }
        }

        // ================================================================
        // HelpBox
        // ================================================================

        public static void HelpBox(
            Rect rect,
            string message,
            MessageType type,
            UnityEngine.Object context = null,
            bool logToConsole = false)
        {
            EditorGUI.HelpBox(
                rect,
                message,
                type);

            if (logToConsole)
            {
                DebugLogMessage(
                    message,
                    type,
                    context);
            }
        }

        public static void HelpBox_Layout(
            string message,
            MessageType type,
            UnityEngine.Object context = null,
            bool logToConsole = false)
        {
            EditorGUILayout.HelpBox(
                message,
                type);

            if (logToConsole)
            {
                DebugLogMessage(
                    message,
                    type,
                    context);
            }
        }

        // ================================================================
        // Readonly Field
        // ================================================================

        public static bool Field_Layout(
            object value,
            string label)
        {
            if (value == null)
            {
                EditorGUILayout.LabelField(
                    label,
                    "<Null>");

                return true;
            }

            using (
                new EditorGUI.DisabledScope(
                    disabled: true))
            {
                Type valueType =
                    value.GetType();

                if (valueType == typeof(bool))
                {
                    EditorGUILayout.Toggle(
                        label,
                        (bool)value);
                }
                else if (valueType == typeof(short))
                {
                    EditorGUILayout.IntField(
                        label,
                        (short)value);
                }
                else if (valueType == typeof(ushort))
                {
                    EditorGUILayout.IntField(
                        label,
                        (ushort)value);
                }
                else if (valueType == typeof(int))
                {
                    EditorGUILayout.IntField(
                        label,
                        (int)value);
                }
                else if (valueType == typeof(uint))
                {
                    EditorGUILayout.LongField(
                        label,
                        (uint)value);
                }
                else if (valueType == typeof(long))
                {
                    EditorGUILayout.LongField(
                        label,
                        (long)value);
                }
                else if (valueType == typeof(ulong))
                {
                    EditorGUILayout.TextField(
                        label,
                        ((ulong)value).ToString());
                }
                else if (valueType == typeof(float))
                {
                    EditorGUILayout.FloatField(
                        label,
                        (float)value);
                }
                else if (valueType == typeof(double))
                {
                    EditorGUILayout.DoubleField(
                        label,
                        (double)value);
                }
                else if (valueType == typeof(string))
                {
                    EditorGUILayout.TextField(
                        label,
                        (string)value);
                }
                else if (valueType == typeof(Vector2))
                {
                    EditorGUILayout.Vector2Field(
                        label,
                        (Vector2)value);
                }
                else if (valueType == typeof(Vector3))
                {
                    EditorGUILayout.Vector3Field(
                        label,
                        (Vector3)value);
                }
                else if (valueType == typeof(Vector4))
                {
                    EditorGUILayout.Vector4Field(
                        label,
                        (Vector4)value);
                }
                else if (valueType == typeof(Vector2Int))
                {
                    EditorGUILayout.Vector2IntField(
                        label,
                        (Vector2Int)value);
                }
                else if (valueType == typeof(Vector3Int))
                {
                    EditorGUILayout.Vector3IntField(
                        label,
                        (Vector3Int)value);
                }
                else if (valueType == typeof(Color))
                {
                    EditorGUILayout.ColorField(
                        label,
                        (Color)value);
                }
                else if (valueType == typeof(Bounds))
                {
                    EditorGUILayout.BoundsField(
                        label,
                        (Bounds)value);
                }
                else if (valueType == typeof(Rect))
                {
                    EditorGUILayout.RectField(
                        label,
                        (Rect)value);
                }
                else if (valueType == typeof(RectInt))
                {
                    EditorGUILayout.RectIntField(
                        label,
                        (RectInt)value);
                }
                else if (
                    typeof(UnityEngine.Object)
                        .IsAssignableFrom(
                            valueType))
                {
                    EditorGUILayout.ObjectField(
                        label,
                        (UnityEngine.Object)value,
                        valueType,
                        true);
                }
                else if (
                    valueType.IsEnum)
                {
                    EditorGUILayout.EnumPopup(
                        label,
                        (Enum)value);
                }
                else
                {
                    return false;
                }

                return true;
            }
        }

        // ================================================================
        // Debug
        // ================================================================

        private static void DebugLogMessage(
            string message,
            MessageType type,
            UnityEngine.Object context)
        {
            switch (type)
            {
                case MessageType.None:
                case MessageType.Info:

                    Debug.Log(
                        message,
                        context);

                    break;

                case MessageType.Warning:

                    Debug.LogWarning(
                        message,
                        context);

                    break;

                case MessageType.Error:

                    Debug.LogError(
                        message,
                        context);

                    break;
            }
        }
    }
}

#endif