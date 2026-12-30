using System;
using System.Collections.Generic;
using System.Reflection;

#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013 // Property or event is not cleaned up
#pragma warning disable UAL0010 // Class is not cleaned up

#endif
namespace AbeAttributes.Editor
{
    internal static class AbeMemberScanner
    {
        private static readonly Dictionary<
            Type,
            FieldInfo[]>
            FieldCache =
                new Dictionary<
                    Type,
                    FieldInfo[]>();

        private static readonly Dictionary<
            Type,
            PropertyInfo[]>
            PropertyCache =
                new Dictionary<
                    Type,
                    PropertyInfo[]>();

        private static readonly Dictionary<
            Type,
            MethodInfo[]>
            MethodCache =
                new Dictionary<
                    Type,
                    MethodInfo[]>();

        // ================================================================
        // All Fields
        // ================================================================

        public static IReadOnlyList<FieldInfo>
            GetAllFields(
                Type type)
        {
            if (type == null)
            {
                return Array.Empty<FieldInfo>();
            }

            if (FieldCache.TryGetValue(
                type,
                out FieldInfo[] cached))
            {
                return cached;
            }

            List<FieldInfo> result =
                new List<FieldInfo>();

            List<Type> types =
                GetSelfAndBaseTypes(
                    type);

            // Base -> Derived.
            for (int i = types.Count - 1;
                 i >= 0;
                 i--)
            {
                FieldInfo[] fields =
                    types[i].GetFields(
                        BindingFlags.Instance
                        | BindingFlags.Static
                        | BindingFlags.NonPublic
                        | BindingFlags.Public
                        | BindingFlags.DeclaredOnly);

                result.AddRange(
                    fields);
            }

            FieldInfo[] finalResult =
                result.ToArray();

            FieldCache[type] =
                finalResult;

            return finalResult;
        }

        // ================================================================
        // All Properties
        // ================================================================

        public static IReadOnlyList<PropertyInfo>
            GetAllProperties(
                Type type)
        {
            if (type == null)
            {
                return Array.Empty<PropertyInfo>();
            }

            if (PropertyCache.TryGetValue(
                type,
                out PropertyInfo[] cached))
            {
                return cached;
            }

            List<PropertyInfo> result =
                new List<PropertyInfo>();

            List<Type> types =
                GetSelfAndBaseTypes(
                    type);

            // Base -> Derived.
            for (int i = types.Count - 1;
                 i >= 0;
                 i--)
            {
                PropertyInfo[] properties =
                    types[i].GetProperties(
                        BindingFlags.Instance
                        | BindingFlags.Static
                        | BindingFlags.NonPublic
                        | BindingFlags.Public
                        | BindingFlags.DeclaredOnly);

                result.AddRange(
                    properties);
            }

            PropertyInfo[] finalResult =
                result.ToArray();

            PropertyCache[type] =
                finalResult;

            return finalResult;
        }

        // ================================================================
        // All Methods
        // ================================================================

        public static IReadOnlyList<MethodInfo>
            GetAllMethods(
                Type type)
        {
            if (type == null)
            {
                return Array.Empty<MethodInfo>();
            }

            if (MethodCache.TryGetValue(
                type,
                out MethodInfo[] cached))
            {
                return cached;
            }

            List<MethodInfo> result =
                new List<MethodInfo>();

            List<Type> types =
                GetSelfAndBaseTypes(
                    type);

            // Base -> Derived.
            for (int i = types.Count - 1;
                 i >= 0;
                 i--)
            {
                MethodInfo[] methods =
                    types[i].GetMethods(
                        BindingFlags.Instance
                        | BindingFlags.Static
                        | BindingFlags.NonPublic
                        | BindingFlags.Public
                        | BindingFlags.DeclaredOnly);

                result.AddRange(
                    methods);
            }

            MethodInfo[] finalResult =
                result.ToArray();

            MethodCache[type] =
                finalResult;

            return finalResult;
        }

        // ================================================================
        // Named Lookup
        //
        // Conditions and dynamic values look members up by name on every
        // Inspector event, so hits and misses are both cached.
        // ================================================================

        private const BindingFlags DeclaredMembers =
            BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.Public
            | BindingFlags.NonPublic
            | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<(Type, string), FieldInfo> NamedFields =
            new Dictionary<(Type, string), FieldInfo>();

        private static readonly Dictionary<(Type, string), PropertyInfo> NamedProperties =
            new Dictionary<(Type, string), PropertyInfo>();

        private static readonly Dictionary<(Type, string), MethodInfo> NamedMethods =
            new Dictionary<(Type, string), MethodInfo>();

        private static readonly Dictionary<(Type, string), MemberInfo> NamedDirectMembers =
            new Dictionary<(Type, string), MemberInfo>();

        public static FieldInfo FindField(Type type, string name)
        {
            return Lookup(NamedFields, type, name, FindDeclaredField);
        }

        public static PropertyInfo FindProperty(Type type, string name)
        {
            return Lookup(NamedProperties, type, name, FindDeclaredProperty);
        }

        /// <summary>
        /// Finds a method by name. When it is overloaded, the overload with the fewest
        /// parameters wins.
        /// </summary>
        public static MethodInfo GetMethod(Type type, string name)
        {
            return Lookup(NamedMethods, type, name, FindDeclaredMethod);
        }

        public static MemberInfo FindFieldOrProperty(Type type, string name)
        {
            return FindField(type, name) ?? (MemberInfo)FindProperty(type, name);
        }

        /// <summary>
        /// Same as <see cref="FindFieldOrProperty"/>, but the most derived type wins even
        /// when a base class has a field with the same name.
        /// </summary>
        public static MemberInfo FindDirectMember(Type type, string name)
        {
            return Lookup(
                NamedDirectMembers,
                type,
                name,
                (current, member) =>
                    FindDeclaredField(current, member)
                    ?? (MemberInfo)FindDeclaredProperty(current, member));
        }

        private static T Lookup<T>(
            Dictionary<(Type, string), T> cache,
            Type type,
            string name,
            Func<Type, string, T> findDeclared)
            where T : MemberInfo
        {
            if (type == null || string.IsNullOrEmpty(name))
                return null;

            (Type, string) key = (type, name);

            if (cache.TryGetValue(key, out T cached))
                return cached;

            T result = null;

            for (Type current = type; current != null && result == null; current = current.BaseType)
                result = findDeclared(current, name);

            cache[key] = result;
            return result;
        }

        private static FieldInfo FindDeclaredField(Type type, string name)
        {
            return type.GetField(name, DeclaredMembers);
        }

        private static PropertyInfo FindDeclaredProperty(Type type, string name)
        {
            PropertyInfo[] properties = type.GetProperties(DeclaredMembers);

            for (int i = 0; i < properties.Length; i++)
            {
                if (properties[i].Name == name && properties[i].GetIndexParameters().Length == 0)
                    return properties[i];
            }

            return null;
        }

        private static MethodInfo FindDeclaredMethod(Type type, string name)
        {
            MethodInfo[] methods = type.GetMethods(DeclaredMembers);
            MethodInfo best = null;

            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name != name)
                    continue;

                if (best == null ||
                    methods[i].GetParameters().Length < best.GetParameters().Length)
                {
                    best = methods[i];
                }
            }

            return best;
        }

        // ================================================================
        // Type Hierarchy
        // ================================================================

        private static List<Type>
            GetSelfAndBaseTypes(
                Type type)
        {
            List<Type> types =
                new List<Type>();

            for (Type current = type;
                 current != null;
                 current = current.BaseType)
            {
                types.Add(
                    current);
            }

            return types;
        }
    }
}