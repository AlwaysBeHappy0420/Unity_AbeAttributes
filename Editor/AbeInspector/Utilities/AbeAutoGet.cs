using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>Finds and assigns the components for AutoGet.</summary>
    internal static class AbeAutoGet
    {
        /// <summary>Returns why the attribute cannot work on this property, or null.</summary>
        public static string GetUsageError(AbeProperty property)
        {
            if (property.SerializedProperty == null)
                return "AutoGet needs a field that Unity serializes.";

            if (!typeof(Component).IsAssignableFrom(GetComponentType(property)))
                return "AutoGet can be used only on component fields, arrays and lists.";

            return property.Tree.Target is Component
                ? null
                : "AutoGet works only on components, not on " + property.Tree.Target.GetType().Name + ".";
        }

        public static bool IsEmpty(SerializedProperty property)
        {
            return property.isArray
                ? property.arraySize == 0
                : property.objectReferenceValue == null;
        }

        /// <summary>
        /// Fills the property on every selected object where it is empty. Each object gets its
        /// own components. Returns the number of objects that changed.
        /// </summary>
        public static int Fill(AbeProperty property, AutoGetAttribute attribute, bool withUndo)
        {
            string path = property.SerializedProperty.propertyPath;
            Type type = GetComponentType(property);
            int filled = 0;

            foreach (UnityEngine.Object target in property.Tree.Targets)
            {
                if (!(target is Component host) || host == null)
                    continue;

                using (SerializedObject serializedObject = new SerializedObject(target))
                {
                    SerializedProperty field = serializedObject.FindProperty(path);

                    if (field == null || !IsEmpty(field))
                        continue;

                    Component[] found = Find(host, type, attribute);

                    if (found.Length == 0)
                        continue;

                    Assign(field, found);
                    filled++;

                    // Opening an Inspector must not create an undo step. Undoing it would only
                    // empty the field until the next redraw.
                    if (withUndo)
                        serializedObject.ApplyModifiedProperties();
                    else
                        serializedObject.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            return filled;
        }

        /// <summary>Fills all AutoGet fields of one object without an Inspector.</summary>
        public static int FillAll(UnityEngine.Object target, bool withUndo)
        {
            if (target == null || !AbeTypeUsage.NeedsAbe(target.GetType()))
                return 0;

            using (SerializedObject serializedObject = new SerializedObject(target))
            using (AbePropertyTree tree = new AbePropertyTree(serializedObject))
                return FillAll(tree.RootProperties, withUndo);
        }

        private static int FillAll(IReadOnlyList<AbeProperty> properties, bool withUndo)
        {
            int filled = 0;

            for (int i = 0; i < properties.Count; i++)
            {
                AbeProperty property = properties[i];
                AutoGetAttribute attribute = property.GetAttribute<AutoGetAttribute>();

                if (attribute != null && GetUsageError(property) == null)
                    filled += Fill(property, attribute, withUndo);
                else if (property.IsGroup || property.DrawsAbeChildren && !property.IsCyclicReference)
                    filled += FillAll(property.Children, withUndo);
            }

            return filled;
        }

        private static void Assign(SerializedProperty field, Component[] components)
        {
            if (!field.isArray)
            {
                field.objectReferenceValue = components[0];
                return;
            }

            field.arraySize = components.Length;

            for (int i = 0; i < components.Length; i++)
                field.GetArrayElementAtIndex(i).objectReferenceValue = components[i];
        }

        private static Type GetComponentType(AbeProperty property)
        {
            return property.IsCollection
                ? AbeCollectionUtility.GetElementType(property.ValueType)
                : property.ValueType;
        }

        private static Component[] Find(Component host, Type type, AutoGetAttribute attribute)
        {
            // A reference to itself is never what a component is looking for.
            return FindAll(host, type, attribute)
                .Where(component => component != null && component != host)
                .ToArray();
        }

        private static IEnumerable<Component> FindAll(Component host, Type type, AutoGetAttribute attribute)
        {
            switch (attribute.Source)
            {
                case AutoGetSource.Children:
                    return host.GetComponentsInChildren(type, attribute.IncludeInactive);

                case AutoGetSource.Parent:
                    return host.GetComponentsInParent(type, attribute.IncludeInactive);

                case AutoGetSource.Scene:
                    return host.gameObject.scene.isLoaded
                        ? host.gameObject.scene
                            .GetRootGameObjects()
                            .SelectMany(root => root.GetComponentsInChildren(type, attribute.IncludeInactive))
                        : Enumerable.Empty<Component>();

                default:
                    return host.GetComponents(type);
            }
        }
    }
}
