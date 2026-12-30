using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Wrap the controls of a custom drawer in this scope to get what PropertyField does by
    /// itself: [Header], [Space], tooltip, bold prefab overrides, the right-click menu and
    /// the mixed value display.
    /// <code>
    /// using (var scope = new AbePropertyScope(property, label))
    ///     EditorGUILayout.Popup(scope.Label, ...);
    /// </code>
    /// </summary>
    public sealed class AbePropertyScope : GUI.Scope
    {
        private readonly bool _isSerialized;

        private readonly bool _oldMixedValue;

        public GUIContent Label { get; }

        public AbePropertyScope(AbeProperty property, GUIContent label)
        {
            AbeEditorGUI.DrawDecorators(property);

            Rect rect = EditorGUILayout.BeginVertical();

            _isSerialized = property.SerializedProperty != null;
            _oldMixedValue = EditorGUI.showMixedValue;

            if (_isSerialized)
            {
                // The returned label is shared by Unity and changes with the next property.
                Label = new GUIContent(
                    EditorGUI.BeginProperty(rect, label, property.SerializedProperty));
            }
            else
            {
                Label = label;
                EditorGUI.showMixedValue = property.State.HasMultipleDifferentValues;
            }
        }

        protected override void CloseScope()
        {
            if (_isSerialized)
                EditorGUI.EndProperty();

            EditorGUI.showMixedValue = _oldMixedValue;
            EditorGUILayout.EndVertical();
        }
    }
}
