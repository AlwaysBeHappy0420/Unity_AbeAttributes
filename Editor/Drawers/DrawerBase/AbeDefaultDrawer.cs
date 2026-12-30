using System;
using System.Collections.Generic;
using System.Reflection;

using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    internal sealed class AbeDefaultDrawer
        : AbeDrawer
    {
        protected override void DrawPropertyLayout(
            AbeProperty property,
            GUIContent label)
        {
            if (property == null)
            {
                return;
            }

            switch (property.Kind)
            {
                case AbePropertyKind.Group:
                    DrawGroup(
                        property,
                        label);

                    return;

                case AbePropertyKind.Serialized:
                case AbePropertyKind.NativeCollectionElement:
                    DrawValue(
                        property,
                        label);

                    return;

                case AbePropertyKind.NonSerializedField:
                    AbeEditorGUI.DrawDecorators(
                        property);

                    DrawValue(
                        property,
                        label);

                    return;

                case AbePropertyKind.NativeProperty:
                    DrawNativeProperty(
                        property,
                        label);

                    return;

                default:
                    return;
            }
        }

        // A group attribute without its own drawer. Never hide the members because of it.
        private static void DrawGroup(
            AbeProperty property,
            GUIContent label)
        {
            EditorGUILayout.LabelField(
                label,
                EditorStyles.boldLabel);

            IReadOnlyList<AbeProperty> children =
                property.Children;

            for (int i = 0;
                 i < children.Count;
                 i++)
            {
                children[i].Draw();
            }
        }

        private void DrawNativeProperty(
            AbeProperty property,
            GUIContent label)
        {
            PropertyInfo propertyInfo =
                property.Info?.PropertyInfo;

            if (propertyInfo == null)
            {
                DrawValue(
                    property,
                    label);

                return;
            }

            if (HasPopToConsoleManual(
                property))
            {
                DrawPopToConsoleManual(
                    property,
                    propertyInfo);
            }

            DrawValue(
                property,
                label);
        }

        private static bool HasPopToConsoleManual(
            AbeProperty property)
        {
            IReadOnlyList<Attribute> attributes =
                property.Attributes;

            for (int i = 0;
                 i < attributes.Count;
                 i++)
            {
                if (attributes[i] is PopToConsoleAttribute attribute &&
                    attribute.Mode == PopToConsoleMode.Manual)
                {
                    return true;
                }
            }

            return false;
        }

        private static void DrawPopToConsoleManual(
            AbeProperty property,
            PropertyInfo propertyInfo)
        {
            if (!GUILayout.Button(
                    "Pop To Console"))
            {
                return;
            }

            object value =
                property.ValueEntry.GetValue();

            PopToConsoleRuntime.OnManual(
                propertyInfo.DeclaringType?.FullName
                ?? "<UnknownType>",
                propertyInfo.Name,
                value);
        }

        private void DrawValue(
            AbeProperty property,
            GUIContent label)
        {
            Type valueType =
                property.ValueEntry.ValueType;

            if (valueType == null)
            {
                EditorGUILayout.LabelField(
                    label,
                    "null");

                return;
            }

            if (AbeCollectionUtility
                .IsCollectionType(
                    valueType))
            {
                return;
            }

            object value =
                property.ValueEntry.GetValue();

            if (property.ValueEntry.ReadError != null)
            {
                EditorGUILayout.LabelField(
                    label,
                    new GUIContent(
                        property.ValueEntry.ReadError,
                        property.ValueEntry.ReadError));

                return;
            }

            // Building children reads every member of the value, so only do it for values
            // that can have some.
            if (CanDrawNestedObject(
                    value) &&
                property.Children.Count > 0)
            {
                DrawNestedObject(
                    property,
                    label,
                    property.Children);

                return;
            }

            DrawDirectValue(
                property,
                label,
                value,
                valueType);
        }

        private static void DrawDirectValue(
            AbeProperty property,
            GUIContent label,
            object value,
            Type valueType)
        {
            bool mixed =
                property.ValueEntry
                    .HasMultipleDifferentValues;

            bool canWrite =
                property.ValueEntry.CanWrite;

            bool oldMixedValue =
                EditorGUI.showMixedValue;

            EditorGUI.showMixedValue =
                mixed;

            object newValue;

            using (new EditorGUI.DisabledScope(
                !canWrite))
            {
                if (AbeValueFieldRegistry.CanDraw(
                        valueType))
                {
                    newValue =
                        AbeValueFieldRegistry.Draw(
                            label,
                            value,
                            valueType);
                }
                else
                {
                    EditorGUILayout.LabelField(
                        label,
                        new GUIContent(
                            value?.ToString()
                            ?? "null"));

                    newValue =
                        value;
                }
            }

            EditorGUI.showMixedValue =
                oldMixedValue;

            if (!ValuesEqual(
                value,
                newValue))
            {
                property.ValueEntry.SetValue(
                    newValue);
            }
        }

        private static void DrawNestedObject(
            AbeProperty property,
            GUIContent label,
            IReadOnlyList<AbeProperty> children)
        {
            SavedBool expandedState =
                property.Context.GetSavedBool(
                    "nestedObject.expanded",
                    false);

            bool expanded =
                expandedState.value;

            // Keep the state from before the click for the rest of this event.
            Rect rect =
                EditorGUILayout.GetControlRect(
                    true,
                    EditorGUIUtility.singleLineHeight);

            bool newExpanded =
                AbeEditorGUI.Foldout(
                    rect,
                    expanded,
                    label);

            if (newExpanded != expanded)
            {
                expandedState.value =
                    newExpanded;
            }

            if (!expanded)
            {
                return;
            }

            EditorGUI.indentLevel++;

            for (int i = 0;
                 i < children.Count;
                 i++)
            {
                children[i].Draw();
            }

            EditorGUI.indentLevel--;
        }

        private static bool CanDrawNestedObject(
            object value)
        {
            if (value == null)
            {
                return false;
            }

            Type type =
                value.GetType();

            if (AbeValueFieldRegistry.CanDraw(
                type))
            {
                return false;
            }

            if (AbeCollectionUtility
                .IsCollectionType(
                    type))
            {
                return false;
            }

            if (typeof(
                    System.Collections.IEnumerable)
                .IsAssignableFrom(type))
            {
                return false;
            }

            if (typeof(Delegate)
                .IsAssignableFrom(type))
            {
                return false;
            }

            return true;
        }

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