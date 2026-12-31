using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbeDrawerPriority(65)]
    public sealed class AutoGetDrawer : AbeAttributeDrawer<AutoGetAttribute>
    {
        // Searching a scene is slow, so do not repeat it with every redraw while nothing is
        // found.
        private const double RetrySeconds = 1.0;

        private double _nextSearch;

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            AutoGetAttribute attribute)
        {
            string error = AbeAutoGet.GetUsageError(property);

            if (error != null)
            {
                EditorGUILayout.HelpBox(error, MessageType.Warning);
                CallNextDrawer(property, label);
                return;
            }

            // Repaint is the last event, so the new value starts with a fresh layout.
            if (Event.current.type == EventType.Repaint &&
                !Application.isPlaying &&
                EditorApplication.timeSinceStartup >= _nextSearch &&
                (property.HasMixedValue || AbeAutoGet.IsEmpty(property.SerializedProperty)))
            {
                _nextSearch = EditorApplication.timeSinceStartup + RetrySeconds;
                property.Tree.Defer(() => Fill(property, attribute));
            }

            CallNextDrawer(property, label);
        }

        private static void Fill(AbeProperty property, AutoGetAttribute attribute)
        {
            if (AbeAutoGet.Fill(property, attribute, false) == 0)
                return;

            property.Tree.NotifyChanged(property, true);
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }
}
