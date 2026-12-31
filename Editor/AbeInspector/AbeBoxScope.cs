using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Draws a box around controls. Use it instead of BeginVertical(EditorStyles.helpBox):
    /// Unity draws foldout arrows on the margin to the left of the Inspector, and inside of
    /// a box they would stick out.
    /// </summary>
    public sealed class AbeBoxScope : GUI.Scope
    {
        private readonly AbeFoldoutMarginScope _margin;

        public AbeBoxScope(GUIStyle style = null)
        {
            EditorGUILayout.BeginVertical(style ?? EditorStyles.helpBox);
            _margin = new AbeFoldoutMarginScope(false);
        }

        protected override void CloseScope()
        {
            _margin.Dispose();
            EditorGUILayout.EndVertical();
        }
    }

    /// <summary>
    /// Sets whether foldout arrows are drawn on the margin to the left of a control, or
    /// inside of it.
    /// </summary>
    internal sealed class AbeFoldoutMarginScope : GUI.Scope
    {
        private readonly bool _oldHierarchyMode;
        private readonly float _oldLabelWidth;

        public AbeFoldoutMarginScope(bool useMargin)
        {
            _oldHierarchyMode = EditorGUIUtility.hierarchyMode;
            _oldLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUIUtility.hierarchyMode = useMargin;

            // Without an explicit value, Unity uses another label width in this mode.
            EditorGUIUtility.labelWidth = _oldLabelWidth;
        }

        protected override void CloseScope()
        {
            EditorGUIUtility.hierarchyMode = _oldHierarchyMode;
            EditorGUIUtility.labelWidth = _oldLabelWidth;
        }
    }
}
