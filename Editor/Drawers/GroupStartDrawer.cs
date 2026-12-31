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
                using (new AbeBoxScope())
                {
                    EditorGUILayout.LabelField(attribute.Name, EditorStyles.boldLabel);
                    DrawChildren(property);
                }

                return;
            }

            EditorGUILayout.BeginVertical();

            // Same distance as for [Header].
            EditorGUILayout.Space(EditorGUIUtility.singleLineHeight * 0.5f);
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

            // On the margin, the arrows would cover the column to the left. The scope also
            // restores the label width.
            using var margin = new AbeFoldoutMarginScope(false);

            // The normal label width would leave no room for the fields.
            EditorGUIUtility.labelWidth /= children.Count;
            EditorGUILayout.BeginHorizontal();

            for (int i = 0; i < children.Count; i++)
            {
                EditorGUILayout.BeginVertical();
                children[i].Draw();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}
