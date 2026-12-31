using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class SubclassSelectorDrawer : AbeAttributeDrawer<SubclassSelectorAttribute>
    {
        private const float FoldoutWidth = 14f;

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            SubclassSelectorAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            SerializedProperty reference = property.SerializedProperty;

            if (reference == null || reference.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUILayout.HelpBox("SubclassSelector needs [SerializeReference].", MessageType.Warning);
                CallNextDrawer(property, label);
                return;
            }

            Type type = property.GetValue()?.GetType();

            // Read before drawing, so a click does not change the controls of this event.
            bool hasChildren =
                type != null &&
                !property.HasMixedValue &&
                (reference.hasVisibleChildren || property.DrawsAbeChildren);

            bool expanded = reference.isExpanded;

            using (var scope = new AbePropertyScope(property, label))
                DrawHeader(property, scope.Label, type, hasChildren);

            if (!hasChildren || !expanded)
                return;

            EditorGUI.indentLevel++;
            DrawContent(property, type);
            EditorGUI.indentLevel--;
        }

        private static void DrawHeader(AbeProperty property, GUIContent label, Type type, bool hasChildren)
        {
            SerializedProperty reference = property.SerializedProperty;
            Rect rect = EditorGUILayout.GetControlRect();

            float labelWidth = !string.IsNullOrEmpty(label.text)
                ? EditorGUIUtility.labelWidth
                : hasChildren ? FoldoutWidth : 0f;

            Rect labelRect = new Rect(rect.x, rect.y, labelWidth, rect.height);
            Rect fieldRect = new Rect(rect.x + labelWidth, rect.y, rect.width - labelWidth, rect.height);

            if (hasChildren)
                reference.isExpanded = AbeEditorGUI.Foldout(labelRect, reference.isExpanded, label);
            else
                EditorGUI.LabelField(labelRect, label);

            string typeName = EditorGUI.showMixedValue
                ? "—"
                : type != null
                    ? ObjectNames.NicifyVariableName(type.Name)
                    : "None";

            // The indent is already part of the label.
            int oldIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            if (EditorGUI.DropdownButton(fieldRect, new GUIContent(typeName), FocusType.Keyboard, EditorStyles.popup))
                ShowTypes(fieldRect, property);

            EditorGUI.indentLevel = oldIndent;
        }

        private static void DrawContent(AbeProperty property, Type type)
        {
            if (property.DrawsAbeChildren)
            {
                IReadOnlyList<AbeProperty> children = property.Children;

                for (int i = 0; i < children.Count; i++)
                    children[i].Draw();

                return;
            }

            if (AbeUnityDrawerUtility.HasTypeDrawer(type))
            {
                EditorGUILayout.PropertyField(property.SerializedProperty, GUIContent.none, true);
                return;
            }

            SerializedProperty child = property.SerializedProperty.Copy();
            SerializedProperty end = property.SerializedProperty.GetEndProperty();
            bool enterChildren = true;

            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                enterChildren = false;
                EditorGUILayout.PropertyField(child, true);
            }
        }

        // ================================================================
        // Selection
        // ================================================================

        private static void ShowTypes(Rect rect, AbeProperty property)
        {
            Type baseType = property.ValueType;
            List<Type> types = AbeSubclassUtility.GetTypes(baseType);

            List<string> labels = new List<string> { "None" };
            labels.AddRange(AbeSubclassUtility.GetLabels(types));

            AbeSearchDropdown.Show(
                rect,
                types.Count == 0
                    ? "No [Serializable] class for " + baseType.Name
                    : ObjectNames.NicifyVariableName(baseType.Name),
                labels,
                index => property.Tree.ApplyChange(
                    () => SetType(property, index == 0 ? null : types[index - 1])));
        }

        internal static void SetType(AbeProperty property, Type type)
        {
            string path = property.SerializedProperty.propertyPath;

            // Every selected object needs its own instance.
            foreach (UnityEngine.Object target in property.Tree.Targets)
            {
                using (SerializedObject serializedObject = new SerializedObject(target))
                {
                    SerializedProperty reference = serializedObject.FindProperty(path);

                    if (reference == null)
                        continue;

                    reference.managedReferenceValue = type == null ? null : Activator.CreateInstance(type, true);
                    reference.isExpanded = type != null;
                    serializedObject.ApplyModifiedProperties();
                }
            }

            property.Tree.NotifyChanged(property, true);
        }
    }

    internal static class AbeSubclassUtility
    {
        private const int MaxFlatTypes = 15;

        public static List<Type> GetTypes(Type baseType)
        {
            // Every class derives from object, which is no useful choice.
            if (baseType == null || baseType == typeof(object))
                return new List<Type>();

            return TypeCache.GetTypesDerivedFrom(baseType)
                .Append(baseType)
                .Where(CanCreate)
                .OrderBy(type => type.Name, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Groups long lists by namespace.</summary>
        public static IEnumerable<string> GetLabels(List<Type> types)
        {
            bool useNamespaces =
                types.Count > MaxFlatTypes &&
                types.Select(type => type.Namespace).Distinct().Count() > 1;

            return types.Select(type =>
            {
                string name = ObjectNames.NicifyVariableName(type.Name);
                return useNamespaces && !string.IsNullOrEmpty(type.Namespace) ? type.Namespace + "/" + name : name;
            });
        }

        // What Unity accepts for [SerializeReference].
        private static bool CanCreate(Type type)
        {
            return type.IsClass &&
                   !type.IsAbstract &&
                   !type.ContainsGenericParameters &&
                   !typeof(UnityEngine.Object).IsAssignableFrom(type) &&
                   type.IsDefined(typeof(SerializableAttribute), false) &&
                   type.GetConstructor(
                       BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                       null,
                       Type.EmptyTypes,
                       null) != null;
        }
    }
}
