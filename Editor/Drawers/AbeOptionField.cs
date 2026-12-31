using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>Draws a value that is picked from a list of options.</summary>
    internal static class AbeOptionField
    {
        // Longer lists are easier to use with a search box.
        private const int MaxPopupOptions = 15;

        public static void Draw(AbeProperty property, GUIContent label, AbeDropdownOptions options)
        {
            using (var scope = new AbePropertyScope(property, label))
            using (new EditorGUI.DisabledScope(options.Values.Count == 0 || !property.CanWrite))
            {
                object value = property.GetValue();

                // -1 shows an empty field when the current value is not an option.
                int selectedIndex = options.Values.Count == 0 ? 0 : options.IndexOf(value);

                if (options.Values.Count > MaxPopupOptions)
                    DrawSearchField(property, scope.Label, options, selectedIndex, value);
                else
                    DrawPopup(property, scope.Label, options, selectedIndex);
            }
        }

        private static void DrawPopup(
            AbeProperty property,
            GUIContent label,
            AbeDropdownOptions options,
            int selectedIndex)
        {
            EditorGUI.BeginChangeCheck();

            int newIndex = EditorGUILayout.Popup(label, selectedIndex, options.Labels);

            if (EditorGUI.EndChangeCheck() && newIndex >= 0 && newIndex < options.Values.Count)
                property.SetValue(options.Values[newIndex]);
        }

        private static void DrawSearchField(
            AbeProperty property,
            GUIContent label,
            AbeDropdownOptions options,
            int selectedIndex,
            object value)
        {
            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), label);

            string text = EditorGUI.showMixedValue
                ? "—"
                : selectedIndex >= 0
                    ? options.Labels[selectedIndex].text
                    : value?.ToString() ?? string.Empty;

            if (!EditorGUI.DropdownButton(rect, new GUIContent(text), FocusType.Keyboard, EditorStyles.popup))
                return;

            AbeSearchDropdown.Show(
                rect,
                property.DefaultLabel.text,
                options.Labels.Select(option => option.text).ToArray(),
                index => property.Tree.ApplyChange(() => property.SetValue(options.Values[index])));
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

        internal static bool AreEqual(object a, object b)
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
