using System;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class EnumFlagsPropertyDrawer : AbeAttributeDrawer<EnumFlagsAttribute>
    {
        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            EnumFlagsAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            if (!(property.GetValue() is Enum value))
            {
                EditorGUILayout.HelpBox("EnumFlags can be used only on enums.", MessageType.Warning);
                CallNextDrawer(property, label);
                return;
            }

            using (var scope = new AbePropertyScope(property, label))
            {
                EditorGUI.BeginChangeCheck();

                Enum newValue = EditorGUILayout.EnumFlagsField(scope.Label, value);

                if (EditorGUI.EndChangeCheck())
                    property.SetValue(newValue);
            }
        }
    }
}
