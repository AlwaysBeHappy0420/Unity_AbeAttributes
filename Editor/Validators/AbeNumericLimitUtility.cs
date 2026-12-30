using System;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>Shared logic of MinValue and MaxValue.</summary>
    internal static class AbeNumericLimitUtility
    {
        private const string SupportedTypes = "int, float, Vector or VectorInt";

        public static bool IsSupported(Type type)
        {
            return type == typeof(int) ||
                   type == typeof(float) ||
                   type == typeof(Vector2) ||
                   type == typeof(Vector3) ||
                   type == typeof(Vector4) ||
                   type == typeof(Vector2Int) ||
                   type == typeof(Vector3Int);
        }

        public static bool TryGetLimit(
            AbeProperty property,
            float fixedLimit,
            string memberName,
            out float limit,
            out string error)
        {
            limit = fixedLimit;
            error = null;

            if (string.IsNullOrEmpty(memberName))
                return true;

            if (!AbeMemberResolver.TryReadUpwards(property, memberName, out object value, out error))
                return false;

            if (AbeReflectionUtility.TryConvertToFloat(value, out limit))
                return true;

            error = "'" + memberName + "' must be a number.";
            return false;
        }

        public static void Validate(
            AbeProperty property,
            string attributeName,
            float fixedLimit,
            string memberName)
        {
            // The limit applies to each element, not to the list.
            if (property.IsCollection)
                return;

            if (!IsSupported(property.ValueType))
            {
                property.State.AddMessage(
                    attributeName + " can be used only on " + SupportedTypes + " fields.",
                    UnityEditor.MessageType.Warning);

                return;
            }

            if (!TryGetLimit(property, fixedLimit, memberName, out _, out string error))
                property.State.AddError(attributeName + ": " + error);
        }

        public static void Constrain(AbeProperty property, float fixedLimit, string memberName, bool isMinimum)
        {
            if (property.IsCollection || !property.CanWrite || !IsSupported(property.ValueType))
                return;

            // The shown value belongs to the first object. Writing it back would copy it
            // to the others, so wait until the user edits the field.
            if (property.HasMixedValue)
                return;

            if (!TryGetLimit(property, fixedLimit, memberName, out float limit, out _))
                return;

            object current = property.GetValue();

            if (current == null)
                return;

            object limited = Limit(current, limit, isMinimum);

            if (!limited.Equals(current))
                property.SetValue(limited);
        }

        public static object Limit(object value, float limit, bool isMinimum)
        {
            switch (value)
            {
                case int v:
                    return LimitInt(v, limit, isMinimum);

                case float v:
                    return LimitFloat(v, limit, isMinimum);

                case Vector2 v:
                    return new Vector2(
                        LimitFloat(v.x, limit, isMinimum),
                        LimitFloat(v.y, limit, isMinimum));

                case Vector3 v:
                    return new Vector3(
                        LimitFloat(v.x, limit, isMinimum),
                        LimitFloat(v.y, limit, isMinimum),
                        LimitFloat(v.z, limit, isMinimum));

                case Vector4 v:
                    return new Vector4(
                        LimitFloat(v.x, limit, isMinimum),
                        LimitFloat(v.y, limit, isMinimum),
                        LimitFloat(v.z, limit, isMinimum),
                        LimitFloat(v.w, limit, isMinimum));

                case Vector2Int v:
                    return new Vector2Int(
                        LimitInt(v.x, limit, isMinimum),
                        LimitInt(v.y, limit, isMinimum));

                case Vector3Int v:
                    return new Vector3Int(
                        LimitInt(v.x, limit, isMinimum),
                        LimitInt(v.y, limit, isMinimum),
                        LimitInt(v.z, limit, isMinimum));

                default:
                    return value;
            }
        }

        private static float LimitFloat(float value, float limit, bool isMinimum)
        {
            return isMinimum ? Mathf.Max(value, limit) : Mathf.Min(value, limit);
        }

        private static int LimitInt(int value, float limit, bool isMinimum)
        {
            // Compare as double: large ints lose digits as float and would be "limited" to
            // a different number although they are inside the range.
            if (isMinimum ? value >= (double)limit : value <= (double)limit)
                return value;

            double rounded = isMinimum ? Math.Ceiling(limit) : Math.Floor(limit);
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, rounded));
        }
    }
}
