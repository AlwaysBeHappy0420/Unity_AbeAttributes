using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class DropdownPropertyDrawer : AbeAttributeDrawer<DropdownAttribute>
    {
        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            DropdownAttribute attribute)
        {
            // The dropdown belongs to each element. The collection drawer draws the list
            // and every element creates its own dropdown.
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            if (!TryGetOptions(property, attribute.ValuesName, out AbeDropdownOptions options, out string error))
            {
                EditorGUILayout.HelpBox("Dropdown: " + error, MessageType.Error);
                CallNextDrawer(property, label);
                return;
            }

            using (var scope = new AbePropertyScope(property, label))
            using (new EditorGUI.DisabledScope(options.Values.Count == 0 || !property.CanWrite))
            {
                // -1 shows an empty field when the current value is not an option.
                int selectedIndex = options.IndexOf(property.GetValue());

                EditorGUI.BeginChangeCheck();

                int newIndex = EditorGUILayout.Popup(
                    scope.Label,
                    options.Values.Count == 0 ? 0 : selectedIndex,
                    options.Labels);

                if (EditorGUI.EndChangeCheck() && newIndex >= 0 && newIndex < options.Values.Count)
                    property.SetValue(options.Values[newIndex]);
            }
        }

        private static bool TryGetOptions(
            AbeProperty property,
            string valuesName,
            out AbeDropdownOptions options,
            out string error)
        {
            options = null;

            // An element of a list is a value of its own, so the option list is usually
            // found on the object around it.
            if (!AbeMemberResolver.TryReadUpwards(property, valuesName, out object source, out error))
                return false;

            options = AbeDropdownOptions.Create(source);

            if (options != null)
                return true;

            error = "'" + valuesName + "' must return a list, an array or a DropdownList.";
            return false;
        }
    }

    internal sealed class AbeDropdownOptions
    {
        public List<object> Values { get; } = new List<object>();

        public GUIContent[] Labels { get; private set; }

        private AbeDropdownOptions()
        {
        }

        /// <summary>Returns null when the source is not a list of options.</summary>
        public static AbeDropdownOptions Create(object source)
        {
            if (source is string || !(source is IEnumerable enumerable))
                return null;

            AbeDropdownOptions result = new AbeDropdownOptions();
            List<string> labels = new List<string>();

            // A DropdownList has a display name for each value.
            if (source is IDropdownList dropdownList)
            {
                foreach (KeyValuePair<string, object> option in dropdownList)
                {
                    labels.Add(option.Key);
                    result.Values.Add(option.Value);
                }
            }
            else
            {
                foreach (object value in enumerable)
                {
                    labels.Add(value?.ToString() ?? "<Null>");
                    result.Values.Add(value);
                }
            }

            if (labels.Count == 0)
                labels.Add("<No Values>");

            result.Labels = labels.ConvertAll(text => new GUIContent(text)).ToArray();
            return result;
        }

        public int IndexOf(object value)
        {
            for (int i = 0; i < Values.Count; i++)
            {
                if (AreEqual(value, Values[i]))
                    return i;
            }

            return -1;
        }

        private static bool AreEqual(object a, object b)
        {
            if (Equals(a, b))
                return true;

            // Unity has its own null for missing references.
            if (a is UnityEngine.Object || b is UnityEngine.Object)
                return a as UnityEngine.Object == b as UnityEngine.Object;

            // Options can be int for a float field and the other way around.
            return IsNumeric(a) && IsNumeric(b) && Convert.ToDouble(a) == Convert.ToDouble(b);
        }

        private static bool IsNumeric(object value)
        {
            switch (Type.GetTypeCode(value?.GetType()))
            {
                case TypeCode.Byte:
                case TypeCode.SByte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Single:
                case TypeCode.Double:
                case TypeCode.Decimal:
                    return !value.GetType().IsEnum;

                default:
                    return false;
            }
        }
    }
}
