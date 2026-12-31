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

            AbeOptionField.Draw(property, label, options);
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
}
