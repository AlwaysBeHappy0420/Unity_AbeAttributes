using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbePropertyKindDrawer(AbePropertyKind.Serialized)]
    internal sealed class AbeSerializedPropertyDrawer : AbePropertyKindDrawer
    {
        internal override AbePropertyKind PropertyKind => AbePropertyKind.Serialized;

        protected override void DrawPropertyKindLayout(AbeProperty property, GUIContent label)
        {
            SerializedProperty serializedProperty = property.SerializedProperty;

            if (serializedProperty == null)
                return;

            if (serializedProperty.propertyPath == "m_Script")
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.PropertyField(serializedProperty, label, false);

                return;
            }

            // Collections with a known type never get here, the collection drawer comes
            // first. For everything without Abe inside, Unity draws the children too. This
            // also keeps PropertyDrawers of other packages, such as Addressables, intact.
            if (property.IsCollection || !property.DrawsAbeChildren)
            {
                EditorGUILayout.PropertyField(serializedProperty, label, true);
                return;
            }

            // Read before drawing: a click on the foldout must not add controls in the
            // middle of a GUI event.
            bool expanded = serializedProperty.isExpanded;

            EditorGUILayout.PropertyField(serializedProperty, label, false);

            if (!expanded)
                return;

            EditorGUI.indentLevel++;

            IReadOnlyList<AbeProperty> children = property.Children;

            for (int i = 0; i < children.Count; i++)
                children[i].Draw();

            EditorGUI.indentLevel--;
        }
    }
}
