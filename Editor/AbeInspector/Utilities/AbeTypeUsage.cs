using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013 // Property or event is not cleaned up
#pragma warning disable UAL0010 // Class is not cleaned up

#endif
namespace AbeAttributes.Editor
{
    /// <summary>
    /// Answers "does this type need Abe at all?".
    /// Types that do not are handed back to Unity, which keeps the framework out of the
    /// way of other Inspectors and avoids building property trees for them.
    /// </summary>
    internal static class AbeTypeUsage
    {
        private const BindingFlags DeclaredMembers =
            BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.Public
            | BindingFlags.NonPublic
            | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<Type, bool> Cache = new Dictionary<Type, bool>();

        /// <summary>
        /// True when the type, or any type it serializes, has an Abe attribute or a custom
        /// Abe value drawer.
        /// </summary>
        public static bool NeedsAbe(Type type)
        {
            if (type == null)
                return false;

            if (Cache.TryGetValue(type, out bool cached))
                return cached;

            HashSet<Type> visited = new HashSet<Type>();
            bool result = Visit(type, visited, true);

            // A negative answer covers everything that was visited. A positive one stops
            // early, so it says nothing about the other types.
            if (result)
            {
                Cache[type] = true;
            }
            else
            {
                Cache[type] = false;

                foreach (Type clean in visited)
                {
                    if (!typeof(UnityEngine.Object).IsAssignableFrom(clean))
                        Cache[clean] = false;
                }
            }

            return result;
        }

        private static bool Visit(Type type, HashSet<Type> visited, bool isRoot)
        {
            if (type == null)
                return false;

            if (!isRoot && AbeDrawerLocator.HasCustomValueDrawer(type))
                return true;

            if (AbeCollectionUtility.IsCollectionType(type))
                return Visit(AbeCollectionUtility.GetElementType(type), visited, false);

            // Object references are drawn as a single field, so what is inside the
            // referenced object does not matter here.
            if (!isRoot && typeof(UnityEngine.Object).IsAssignableFrom(type))
                return false;

            if (IsBuiltIn(type) || !visited.Add(type))
                return false;

            if (Cache.TryGetValue(type, out bool cached))
                return cached;

            for (Type current = type; current != null && !IsBuiltIn(current); current = current.BaseType)
            {
                if (DeclaresAbeAttribute(current))
                    return true;

                FieldInfo[] fields = current.GetFields(DeclaredMembers);

                for (int i = 0; i < fields.Length; i++)
                {
                    if (VisitField(fields[i], visited))
                        return true;
                }
            }

            return false;
        }

        private static bool VisitField(FieldInfo field, HashSet<Type> visited)
        {
            if (field.IsStatic || field.IsNotSerialized)
                return false;

            if (field.IsDefined(typeof(SerializeReference), false))
                return VisitReferenceField(field.FieldType, visited);

            if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), false))
                return false;

            return Visit(field.FieldType, visited, false);
        }

        private static bool VisitReferenceField(Type fieldType, HashSet<Type> visited)
        {
            Type type = AbeCollectionUtility.IsCollectionType(fieldType)
                ? AbeCollectionUtility.GetElementType(fieldType)
                : fieldType;

            if (type == null)
                return false;

            if (Visit(type, visited, false))
                return true;

            // [SerializeReference] stores the concrete type, which can be any subclass.
            // For plain object that is every type in the project, so stay with Abe.
            if (type == typeof(object))
                return true;

            foreach (Type derived in TypeCache.GetTypesDerivedFrom(type))
            {
                if (!derived.ContainsGenericParameters && Visit(derived, visited, false))
                    return true;
            }

            return false;
        }

        private static bool DeclaresAbeAttribute(Type type)
        {
            MemberInfo[] members = type.GetMembers(DeclaredMembers);

            for (int i = 0; i < members.Length; i++)
            {
                if (members[i] is Type)
                    continue;

                if (members[i].IsDefined(typeof(AbeAttribute), true))
                    return true;
            }

            return false;
        }

        private static bool IsBuiltIn(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type.IsPointer || type == typeof(string) || type == typeof(object))
                return true;

            string assembly = type.Assembly.GetName().Name;

            return assembly == "mscorlib" ||
                   assembly == "netstandard" ||
                   assembly == "System" ||
                   assembly.StartsWith("System.", StringComparison.Ordinal) ||
                   assembly == "UnityEngine" ||
                   assembly.StartsWith("UnityEngine.", StringComparison.Ordinal) ||
                   assembly == "UnityEditor" ||
                   assembly.StartsWith("UnityEditor.", StringComparison.Ordinal);
        }
    }
}
