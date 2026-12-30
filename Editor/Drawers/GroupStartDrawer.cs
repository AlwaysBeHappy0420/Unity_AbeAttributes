using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbeDrawerPriority(80)]
    public sealed class GroupStartDrawer : AbeGroupDrawer<GroupStartAttribute>
    {
        protected override void DrawGroupPropertyLayout(
            AbeProperty property,
            GUIContent label,
            GroupStartAttribute attribute)
        {
            if (attribute.Style == GroupStyle.Box)
            {
                AbeEditorGUI.BeginBoxGroup_Layout(attribute.Name);
                DrawChildren(property);
                AbeEditorGUI.EndBoxGroup_Layout();
                return;
            }

            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(attribute.Name, EditorStyles.boldLabel);

            if (attribute.Style == GroupStyle.Horizontal)
                DrawChildrenHorizontal(property.Children);
            else
                DrawChildren(property);

            EditorGUILayout.EndVertical();
        }

        private static void DrawChildrenHorizontal(IReadOnlyList<AbeProperty> children)
        {
            if (children.Count == 0)
                return;

            float oldLabelWidth = EditorGUIUtility.labelWidth;

            // The normal label width would leave no room for the fields.
            EditorGUIUtility.labelWidth = oldLabelWidth / children.Count;
            EditorGUILayout.BeginHorizontal();

            for (int i = 0; i < children.Count; i++)
            {
                EditorGUILayout.BeginVertical();
                children[i].Draw();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = oldLabelWidth;
        }
    }
}
