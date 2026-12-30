using System;
using UnityEditor;

namespace AbeAttributes.Editor
{
    internal sealed class AbeSerializedValueAccessor
    {
        private readonly AbeValueEntry _entry;
        private readonly AbeProperty _property;

        public AbeSerializedValueAccessor(
            AbeValueEntry entry,
            AbeProperty property)
        {
            _entry =
                entry;

            _property =
                property;
        }

        // ================================================================
        // Get
        // ================================================================

        public object GetValueForTarget(
            UnityEngine.Object target)
        {
            if (target == null)
            {
                return null;
            }

            SerializedProperty serializedProperty =
                _property.SerializedProperty;

            if (serializedProperty == null)
            {
                return null;
            }

            string propertyPath =
                serializedProperty.propertyPath;

            if (string.IsNullOrEmpty(propertyPath))
            {
                return null;
            }

            // ------------------------------------------------------------
            // Single target
            // ------------------------------------------------------------

            if (_property.Tree.Targets.Length == 1 &&
                ReferenceEquals(
                    _property.Tree.Target,
                    target))
            {
                return GetSerializedValue(
                    serializedProperty);
            }

            // ------------------------------------------------------------
            // Multi target
            // ------------------------------------------------------------

            using SerializedObject targetSerializedObject =
                new SerializedObject(
                    target);

            targetSerializedObject
                .UpdateIfRequiredOrScript();

            SerializedProperty targetProperty =
                targetSerializedObject
                    .FindProperty(
                        propertyPath);

            if (targetProperty == null)
            {
                return null;
            }

            return GetSerializedValue(
                targetProperty);
        }

        private object GetSerializedValue(
            SerializedProperty property)
        {
            if (property == null)
            {
                return null;
            }

            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    return GetIntegerValue(
                        property,
                        _entry.ValueType);

                case SerializedPropertyType.Boolean:
                    return property.boolValue;

                case SerializedPropertyType.Float:
                    if (_entry.ValueType == typeof(double))
                    {
                        return property.doubleValue;
                    }

                    return property.floatValue;

                case SerializedPropertyType.String:
                    return property.stringValue;

                case SerializedPropertyType.Color:
                    return property.colorValue;

                case SerializedPropertyType.ObjectReference:
                    return property.objectReferenceValue;

                case SerializedPropertyType.Vector2:
                    return property.vector2Value;

                case SerializedPropertyType.Vector3:
                    return property.vector3Value;

                case SerializedPropertyType.Vector4:
                    return property.vector4Value;

                case SerializedPropertyType.Vector2Int:
                    return property.vector2IntValue;

                case SerializedPropertyType.Vector3Int:
                    return property.vector3IntValue;

                case SerializedPropertyType.Rect:
                    return property.rectValue;

                case SerializedPropertyType.RectInt:
                    return property.rectIntValue;

                case SerializedPropertyType.Bounds:
                    return property.boundsValue;

                case SerializedPropertyType.BoundsInt:
                    return property.boundsIntValue;

                case SerializedPropertyType.Enum:
                    if (!_entry.ValueType.IsEnum)
                    {
                        return property.intValue;
                    }

                    return Enum.ToObject(
                        _entry.ValueType,
                        property.intValue);

                default:
                    return AbeReflectionUtility.GetValue(
                        property.serializedObject
                            ?.targetObject,
                        property.propertyPath);
            }
        }

        private static object GetIntegerValue(
            SerializedProperty property,
            Type valueType)
        {
            if (valueType == null ||
                valueType == typeof(int))
            {
                return property.intValue;
            }

            if (valueType.IsEnum)
            {
                return Enum.ToObject(
                    valueType,
                    property.intValue);
            }

            // intValue cuts off long, uint and ulong.
            long value =
                property.longValue;

            switch (Type.GetTypeCode(valueType))
            {
                case TypeCode.Int64:
                    return value;

                case TypeCode.UInt64:
                    return unchecked((ulong)value);

                case TypeCode.UInt32:
                    return unchecked((uint)value);

                case TypeCode.Int16:
                    return unchecked((short)value);

                case TypeCode.UInt16:
                    return unchecked((ushort)value);

                case TypeCode.Byte:
                    return unchecked((byte)value);

                case TypeCode.SByte:
                    return unchecked((sbyte)value);

                default:
                    return property.intValue;
            }
        }

        // ================================================================
        // Set
        // ================================================================

        /// <summary>
        /// Returns true when the value was written to the object directly, which means
        /// that ApplyModifiedProperties will not report the change.
        /// </summary>
        public bool SetValue(
            object value)
        {
            SerializedProperty property =
                _property.SerializedProperty;

            if (property == null)
            {
                return false;
            }

            // Unity SerializedObject / SerializedProperty
            // owns the normal serialized Undo workflow.

            return SetSerializedPropertyValue(
                property,
                value);
        }

        // ================================================================
        // Set For Target
        //
        // Used by nested struct/property-chain write-back.
        // ================================================================

        public bool SetValueForTarget(
            UnityEngine.Object target,
            string propertyPath,
            object value)
        {
            if (target == null ||
                string.IsNullOrEmpty(propertyPath))
            {
                return false;
            }

            using SerializedObject serializedObject =
                new SerializedObject(
                    target);

            serializedObject
                .UpdateIfRequiredOrScript();

            SerializedProperty property =
                serializedObject.FindProperty(
                    propertyPath);

            if (property == null)
            {
                return false;
            }

            SetSerializedPropertyValue(
                property,
                value);

            serializedObject
                .ApplyModifiedProperties();

            return true;
        }

        // ================================================================
        // SerializedProperty Write
        // ================================================================

        private static bool SetSerializedPropertyValue(
            SerializedProperty property,
            object value)
        {
            if (property == null)
            {
                return false;
            }

            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    property.longValue =
                        value is ulong unsignedValue
                            ? unchecked((long)unsignedValue)
                            : Convert.ToInt64(value);
                    break;

                case SerializedPropertyType.Boolean:
                    property.boolValue =
                        value != null &&
                        Convert.ToBoolean(value);
                    break;

                case SerializedPropertyType.Float:
                    if (value is double doubleValue)
                    {
                        property.doubleValue =
                            doubleValue;
                    }
                    else
                    {
                        property.floatValue =
                            Convert.ToSingle(value);
                    }

                    break;

                case SerializedPropertyType.String:
                    property.stringValue =
                        value as string ??
                        string.Empty;
                    break;

                case SerializedPropertyType.Color:
                    if (value is UnityEngine.Color color)
                    {
                        property.colorValue =
                            color;
                    }

                    break;

                case SerializedPropertyType.ObjectReference:
                    property.objectReferenceValue =
                        value as UnityEngine.Object;
                    break;

                case SerializedPropertyType.Vector2:
                    if (value is UnityEngine.Vector2 vector2)
                    {
                        property.vector2Value =
                            vector2;
                    }

                    break;

                case SerializedPropertyType.Vector3:
                    if (value is UnityEngine.Vector3 vector3)
                    {
                        property.vector3Value =
                            vector3;
                    }

                    break;

                case SerializedPropertyType.Vector4:
                    if (value is UnityEngine.Vector4 vector4)
                    {
                        property.vector4Value =
                            vector4;
                    }

                    break;

                case SerializedPropertyType.Vector2Int:
                    if (value is UnityEngine.Vector2Int vector2Int)
                    {
                        property.vector2IntValue =
                            vector2Int;
                    }

                    break;

                case SerializedPropertyType.Vector3Int:
                    if (value is UnityEngine.Vector3Int vector3Int)
                    {
                        property.vector3IntValue =
                            vector3Int;
                    }

                    break;

                case SerializedPropertyType.Rect:
                    if (value is UnityEngine.Rect rect)
                    {
                        property.rectValue =
                            rect;
                    }

                    break;

                case SerializedPropertyType.RectInt:
                    if (value is UnityEngine.RectInt rectInt)
                    {
                        property.rectIntValue =
                            rectInt;
                    }

                    break;

                case SerializedPropertyType.Bounds:
                    if (value is UnityEngine.Bounds bounds)
                    {
                        property.boundsValue =
                            bounds;
                    }

                    break;

                case SerializedPropertyType.BoundsInt:
                    if (value is UnityEngine.BoundsInt boundsInt)
                    {
                        property.boundsIntValue =
                            boundsInt;
                    }

                    break;

                case SerializedPropertyType.Enum:
                    property.intValue =
                        unchecked((int)Convert.ToInt64(value));
                    break;

                default:
                    SetGenericSerializedValue(
                        property,
                        value);
                    return true;
            }

            return false;
        }

        // ================================================================
        // Generic Serialized Value
        // ================================================================

        private static void SetGenericSerializedValue(
            SerializedProperty property,
            object value)
        {
            if (property == null)
            {
                return;
            }

            string propertyPath =
                property.propertyPath;

            foreach (UnityEngine.Object target
                     in property.serializedObject.targetObjects)
            {
                if (target == null)
                {
                    continue;
                }

                Undo.RecordObject(
                    target,
                    "Change " + property.displayName);

                AbeReflectionUtility.SetValue(
                    target,
                    propertyPath,
                    value);

                EditorUtility.SetDirty(
                    target);
            }
        }
    }
}