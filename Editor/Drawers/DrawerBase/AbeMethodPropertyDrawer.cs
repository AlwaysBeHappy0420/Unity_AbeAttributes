using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbePropertyKindDrawer(AbePropertyKind.Method)]
    internal sealed class AbeMethodPropertyDrawer
        : AbePropertyKindDrawer
    {
        internal override AbePropertyKind PropertyKind =>
            AbePropertyKind.Method;

        protected override void DrawPropertyKindLayout(
            AbeProperty property,
            GUIContent label)
        {
            MethodInfo method =
                property.Info?.MethodInfo;

            if (method == null)
            {
                return;
            }

            DrawParameters(
                property,
                method);

            // A method that is only traced has no button, unless it asks for one.
            if (property.HasAttribute<ButtonAttribute>() ||
                !HasPopToConsole(property, PopToConsoleMode.Invoke))
            {
                DrawMethodInvokeButton(
                    property,
                    label);
            }

            if (HasPopToConsole(property, PopToConsoleMode.Manual))
            {
                DrawPopToConsoleManual(
                    method);
            }

            if (method.ReturnType != typeof(void) &&
                property.ValueEntry.HasInvokedMethod)
            {
                DrawReturnValue(
                    property,
                    method.ReturnType);
            }
        }

        // ================================================================
        // Method Invoke
        // ================================================================

        private static void DrawMethodInvokeButton(
            AbeProperty property,
            GUIContent label)
        {
            ButtonAttribute button =
                property.GetAttribute<ButtonAttribute>();

            bool canInvoke =
                property.ValueEntry
                    .CanInvokeMethod() &&
                IsAvailable(
                    button);

            if (!string.IsNullOrEmpty(
                button?.Label))
            {
                label =
                    new GUIContent(
                        button.Label,
                        label.tooltip);
            }

            float height =
                button != null &&
                button.Height > 0f
                    ? button.Height
                    : EditorGUIUtility.singleLineHeight;

            Rect rect =
                EditorGUI.IndentedRect(
                    EditorGUILayout.GetControlRect(
                        false,
                        height));

            using (new EditorGUI.DisabledScope(
                !canInvoke))
            {
                if (GUI.Button(
                    rect,
                    label))
                {
                    // The method can change anything, so run it after this event.
                    property.Tree.Defer(
                        () => InvokeMethod(
                            property));
                }
            }
        }

        private static bool IsAvailable(
            ButtonAttribute button)
        {
            switch (button?.Mode)
            {
                case ButtonMode.EditMode:
                    return !Application.isPlaying;

                case ButtonMode.PlayMode:
                    return Application.isPlaying;

                default:
                    return true;
            }
        }

        private static void InvokeMethod(
            AbeProperty property)
        {
            // Records what the method changes, which also marks the scene as modified.
            if (!Application.isPlaying)
            {
                Undo.RecordObjects(
                    property.Tree.Targets,
                    property.Name);
            }

            property.ValueEntry
                .InvokeMethod(
                    property.ValueEntry
                        .GetMethodParameterValues());

            if (Application.isPlaying)
            {
                return;
            }

            foreach (UnityEngine.Object target
                     in property.Tree.Targets)
            {
                if (target != null &&
                    PrefabUtility.IsPartOfPrefabInstance(target))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(
                        target);
                }
            }
        }

        // ================================================================
        // PopToConsole
        // ================================================================

        private static void DrawPopToConsoleManual(
            MethodInfo method)
        {
            if (!GUILayout.Button(
                    "Pop To Console"))
            {
                return;
            }

            PopToConsoleRuntime.OnManual(
                method.DeclaringType?.FullName
                ?? "<UnknownType>",
                method.Name);
        }

        private static bool HasPopToConsole(
            AbeProperty property,
            PopToConsoleMode mode)
        {
            IReadOnlyList<Attribute> attributes =
                property.Attributes;

            for (int i = 0;
                 i < attributes.Count;
                 i++)
            {
                if (attributes[i] is PopToConsoleAttribute attribute &&
                    attribute.Mode == mode)
                {
                    return true;
                }
            }

            return false;
        }

        // ================================================================
        // Parameters
        // ================================================================

        private static void DrawParameters(
            AbeProperty property,
            MethodInfo method)
        {
            ParameterInfo[] parameters =
                method.GetParameters();

            if (parameters.Length == 0)
            {
                return;
            }

            object[] parameterValues =
                property.ValueEntry
                    .GetMethodParameterValues();

            EditorGUI.indentLevel++;

            for (int i = 0;
                 i < parameters.Length;
                 i++)
            {
                ParameterInfo parameter =
                    parameters[i];

                Type parameterType =
                    parameter.ParameterType;

                if (parameterType.IsByRef ||
                    parameter.IsOut)
                {
                    EditorGUILayout.LabelField(
                        parameter.Name,
                        "ref / out unsupported");

                    continue;
                }

                if (!AbeValueFieldRegistry.CanDraw(
                    parameterType))
                {
                    EditorGUILayout.LabelField(
                        parameter.Name,
                        "Unsupported parameter type");

                    continue;
                }

                object currentValue =
                    i < parameterValues.Length
                        ? parameterValues[i]
                        : null;

                object newValue =
                    AbeValueFieldRegistry.Draw(
                        new GUIContent(
                            ObjectNames.NicifyVariableName(
                                parameter.Name)),
                        currentValue,
                        parameterType);

                if (!ValuesEqual(
                    currentValue,
                    newValue))
                {
                    property.ValueEntry
                        .SetMethodParameterValue(
                            i,
                            newValue);

                    parameterValues =
                        property.ValueEntry
                            .GetMethodParameterValues();
                }
            }

            EditorGUI.indentLevel--;
        }

        // ================================================================
        // Return
        // ================================================================

        private static void DrawReturnValue(
            AbeProperty property,
            Type returnType)
        {
            IReadOnlyList<object> results =
                property.ValueEntry
                    .LastMethodResults;

            EditorGUI.indentLevel++;

            if (results == null ||
                results.Count == 0)
            {
                EditorGUILayout.LabelField(
                    "Return",
                    "No result");

                EditorGUI.indentLevel--;

                return;
            }

            object first =
                results[0];

            bool mixed =
                false;

            for (int i = 1;
                 i < results.Count;
                 i++)
            {
                if (!ValuesEqual(
                    first,
                    results[i]))
                {
                    mixed = true;
                    break;
                }
            }

            bool oldMixedValue =
                EditorGUI.showMixedValue;

            EditorGUI.showMixedValue =
                mixed;

            using (new EditorGUI.DisabledScope(true))
            {
                if (AbeValueFieldRegistry.CanDraw(
                    returnType))
                {
                    AbeValueFieldRegistry.Draw(
                        new GUIContent("Return"),
                        first,
                        returnType);
                }
                else
                {
                    EditorGUILayout.LabelField(
                        "Return",
                        first?.ToString()
                        ?? "null");
                }
            }

            EditorGUI.showMixedValue =
                oldMixedValue;

            EditorGUI.indentLevel--;
        }

        // ================================================================
        // Equality
        // ================================================================

        private static bool ValuesEqual(
            object a,
            object b)
        {
            if (ReferenceEquals(
                a,
                b))
            {
                return true;
            }

            if (a == null ||
                b == null)
            {
                return false;
            }

            return a.Equals(b);
        }
    }
}