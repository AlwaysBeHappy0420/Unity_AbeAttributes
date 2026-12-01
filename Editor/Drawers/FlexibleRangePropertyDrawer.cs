using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class FlexibleRangePropertyDrawer : AbeAttributeDrawer<FlexibleRangeAttribute>
    {
        protected override void DrawAttributePropertyLayout(AbeProperty property, GUIContent label, FlexibleRangeAttribute attribute)
        {
            Type valueType = property.ValueEntry.ValueType;
            if (valueType != typeof(float) && valueType != typeof(int))
            {
                DrawWarningAndFallback(property, label, "FlexibleRange can be used only on int or float fields.");
                return;
            }

            if (!TryGetRange(property, attribute, out float min, out float max, out string error))
            {
                DrawWarningAndFallback(property, label, error);
                return;
            }

            if (valueType == typeof(int))
            {
                min = Mathf.Clamp(Mathf.Ceil(min), int.MinValue, int.MaxValue);
                max = Mathf.Clamp(Mathf.Floor(max), int.MinValue, int.MaxValue);
            }

            if (float.IsNaN(min) || float.IsNaN(max) || float.IsInfinity(min) || float.IsInfinity(max) || min >= max)
            {
                DrawWarningAndFallback(property, label, "FlexibleRange requires a valid range where Min is less than Max.");
                return;
            }

            object currentValue = property.ValueEntry.GetValue();
            bool oldMixedValue = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = property.ValueEntry.HasMultipleDifferentValues;

            EditorGUI.BeginChangeCheck();
            object newValue;
            using (new EditorGUI.DisabledScope(!property.State.Enabled || !property.ValueEntry.CanWrite))
            {
                if (valueType == typeof(float))
                {
                    float value = currentValue is float floatValue ? floatValue : 0f;
                    newValue = EditorGUILayout.Slider(label, value, min, max);
                }
                else
                {
                    int value = currentValue is int intValue ? intValue : 0;
                    newValue = EditorGUILayout.IntSlider(label, value, Mathf.CeilToInt(min), Mathf.FloorToInt(max));
                }
            }

            bool changed = EditorGUI.EndChangeCheck();
            EditorGUI.showMixedValue = oldMixedValue;
            if (changed)
                property.ValueEntry.SetValue(newValue);
        }

        private static bool TryGetRange(AbeProperty property, FlexibleRangeAttribute attribute, out float min, out float max, out string error)
        {
            min = attribute.MinValue;
            max = attribute.MaxValue;
            error = null;

            if (!attribute.UsesDynamicMin && !attribute.UsesDynamicMax)
                return true;

            IReadOnlyList<UnityEngine.Object> targets = property.ValueEntry.Targets;
            int targetCount = targets?.Count ?? 0;
            if (targetCount == 0)
            {
                if (!TryResolveBoundsForTarget(property, property.Tree.Target, attribute, ref min, ref max, out error))
                    return false;
                return true;
            }

            float dynamicMin = float.NegativeInfinity;
            float dynamicMax = float.PositiveInfinity;

            for (int i = 0; i < targetCount; i++)
            {
                UnityEngine.Object target = targets[i];
                if (ReferenceEquals(target, null))
                {
                    error = "FlexibleRange could not resolve a range because a selected target is missing.";
                    return false;
                }

                if (attribute.UsesDynamicMin)
                {
                    if (!TryGetDynamicBound(property, target, attribute.MinValueMember, out float targetMin))
                    {
                        error = "FlexibleRange could not read Min member '" + attribute.MinValueMember + "'. Use a numeric field, property, or parameterless method.";
                        return false;
                    }

                    dynamicMin = Mathf.Max(dynamicMin, targetMin);
                }

                if (attribute.UsesDynamicMax)
                {
                    if (!TryGetDynamicBound(property, target, attribute.MaxValueMember, out float targetMax))
                    {
                        error = "FlexibleRange could not read Max member '" + attribute.MaxValueMember + "'. Use a numeric field, property, or parameterless method.";
                        return false;
                    }

                    dynamicMax = Mathf.Min(dynamicMax, targetMax);
                }
            }

            if (attribute.UsesDynamicMin)
                min = dynamicMin;
            if (attribute.UsesDynamicMax)
                max = dynamicMax;

            return true;
        }

        private static bool TryResolveBoundsForTarget(AbeProperty property, UnityEngine.Object target, FlexibleRangeAttribute attribute, ref float min, ref float max, out string error)
        {
            error = null;
            if (attribute.UsesDynamicMin)
            {
                if (!TryGetDynamicBound(property, target, attribute.MinValueMember, out min))
                {
                    error = "FlexibleRange could not read Min member '" + attribute.MinValueMember + "'.";
                    return false;
                }
            }

            if (attribute.UsesDynamicMax)
            {
                if (!TryGetDynamicBound(property, target, attribute.MaxValueMember, out max))
                {
                    error = "FlexibleRange could not read Max member '" + attribute.MaxValueMember + "'.";
                    return false;
                }
            }

            return true;
        }

        private static bool TryGetDynamicBound(AbeProperty property, UnityEngine.Object target, string memberName, out float value)
        {
            value = 0f;
            if (ReferenceEquals(target, null) || string.IsNullOrEmpty(memberName))
                return false;

            object owner = target;
            try
            {
                if (property.SerializedProperty != null)
                {
                    owner = AbeReflectionUtility.GetParentObject(target, property.SerializedProperty.propertyPath) ?? target;
                }
                else if (ReferenceEquals(target, property.Tree.Target) && property.TargetObject != null)
                {
                    owner = property.TargetObject;
                }

                if (TryReadNumericMember(owner, memberName, out value))
                    return true;

                return !ReferenceEquals(owner, target) && TryReadNumericMember(target, memberName, out value);
            }
            catch
            {
                return false;
            }
        }

        private static bool TryReadNumericMember(object target, string memberName, out float value)
        {
            value = 0f;
            try
            {
                return AbeReflectionUtility.TryGetMemberValue(target, memberName, out object memberValue, out _) && TryConvertToFloat(memberValue, out value);
            }
            catch
            {
                return false;
            }
        }

        private static bool TryConvertToFloat(object value, out float result)
        {
            result = 0f;
            if (value == null || value.GetType().IsEnum)
                return false;

            TypeCode typeCode = Type.GetTypeCode(value.GetType());
            switch (typeCode)
            {
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Single:
                case TypeCode.Double:
                case TypeCode.Decimal:
                    try
                    {
                        result = Convert.ToSingle(value);
                        return !float.IsNaN(result) && !float.IsInfinity(result);
                    }
                    catch
                    {
                        return false;
                    }
                default:
                    return false;
            }
        }

        private void DrawWarningAndFallback(AbeProperty property, GUIContent label, string message)
        {
            EditorGUILayout.HelpBox(message, MessageType.Warning);
            CallNextDrawer(property, label);
        }
    }
}
