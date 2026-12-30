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
    /// Finds out whether Unity already has a PropertyDrawer for a type or field. Those
    /// drawers draw their own children, so Abe must not draw the children again.
    /// </summary>
    internal static class AbeUnityDrawerUtility
    {
        private static readonly FieldInfo DrawerTypeField =
            typeof(CustomPropertyDrawer).GetField("m_Type", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo UseForChildrenField =
            typeof(CustomPropertyDrawer).GetField("m_UseForChildren", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly Dictionary<Type, bool> Cache = new Dictionary<Type, bool>();

        // Target type -> also applies to derived types.
        private static Dictionary<Type, bool> _drawnTypes;

        /// <summary>Whether a PropertyAttribute of the member has its own drawer.</summary>
        public static bool HasAttributeDrawer(MemberInfo member)
        {
            if (member == null)
                return false;

            foreach (PropertyAttribute attribute in member.GetCustomAttributes<PropertyAttribute>(true))
            {
                if (HasTypeDrawer(attribute.GetType()))
                    return true;
            }

            return false;
        }

        public static bool HasTypeDrawer(Type type)
        {
            if (type == null)
                return false;

            if (Cache.TryGetValue(type, out bool cached))
                return cached;

            _drawnTypes ??= CollectDrawnTypes();

            bool result = false;

            for (Type current = type; current != null && !result; current = current.BaseType)
            {
                result = IsDrawn(current, current == type) ||
                         current.IsGenericType && IsDrawn(current.GetGenericTypeDefinition(), current == type);
            }

            Type[] interfaces = type.GetInterfaces();

            for (int i = 0; i < interfaces.Length && !result; i++)
                result = IsDrawn(interfaces[i], false);

            Cache[type] = result;
            return result;
        }

        private static bool IsDrawn(Type type, bool isExactType)
        {
            return _drawnTypes.TryGetValue(type, out bool useForChildren) && (isExactType || useForChildren);
        }

        private static Dictionary<Type, bool> CollectDrawnTypes()
        {
            Dictionary<Type, bool> result = new Dictionary<Type, bool>();

            // Private Unity fields. If a future version renames them, Abe keeps working and
            // only loses this check.
            if (DrawerTypeField == null)
                return result;

            foreach (Type drawerType in TypeCache.GetTypesDerivedFrom<PropertyDrawer>())
            {
                foreach (CustomPropertyDrawer attribute in drawerType.GetCustomAttributes<CustomPropertyDrawer>(true))
                {
                    if (!(DrawerTypeField.GetValue(attribute) is Type target))
                        continue;

                    bool useForChildren =
                        UseForChildrenField != null &&
                        UseForChildrenField.GetValue(attribute) is bool value &&
                        value;

                    result.TryGetValue(target, out bool existing);
                    result[target] = existing || useForChildren;
                }
            }

            return result;
        }
    }
}
