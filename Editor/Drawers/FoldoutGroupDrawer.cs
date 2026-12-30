using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbeDrawerPriority(80)]
    public sealed class FoldoutGroupDrawer : AbeGroupDrawer<FoldoutGroupAttribute>
    {
        private const string ExpandedKey = "foldoutGroup.expanded";

        protected override void DrawGroupPropertyLayout(
            AbeProperty property,
            GUIContent label,
            FoldoutGroupAttribute attribute)
        {
            bool expanded = property.Context.GetBool(ExpandedKey, attribute.Expanded);
            bool newExpanded = AbeEditorGUI.Foldout(
                EditorGUILayout.GetControlRect(),
                expanded,
                label,
                EditorStyles.foldoutHeader);

            if (newExpanded != expanded)
                property.Context.SetBool(ExpandedKey, newExpanded);

            // Draw the state from before the click, so this event keeps its controls.
            if (!expanded)
                return;

            EditorGUI.indentLevel++;
            DrawChildren(property);
            EditorGUI.indentLevel--;
        }
    }
}
