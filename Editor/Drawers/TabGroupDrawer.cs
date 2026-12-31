using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>Holds the tabs that follow each other. Added by the group processor.</summary>
    internal sealed class AbeTabBarAttribute : AbeGroupAttribute
    {
        public AbeTabBarAttribute()
        {
            Name = "Tabs";
        }
    }

    internal sealed class AbeTabBarDrawer : AbeGroupDrawer<AbeTabBarAttribute>
    {
        private const string SelectedKey = "tab.selected";
        private const float BoxMargin = 60f;

        private readonly List<int> _visibleTabs = new List<int>();

        protected override void DrawGroupPropertyLayout(
            AbeProperty property,
            GUIContent label,
            AbeTabBarAttribute attribute)
        {
            IReadOnlyList<AbeProperty> tabs = property.Children;

            // A tab with ShowIf can disappear, also while it is open.
            if (property.Tree.IsLayoutPass)
            {
                _visibleTabs.Clear();

                for (int i = 0; i < tabs.Count; i++)
                {
                    property.Tree.UpdateState(tabs[i]);

                    if (tabs[i].State.Visible)
                        _visibleTabs.Add(i);
                }
            }

            if (_visibleTabs.Count == 0)
                return;

            int selected = Mathf.Max(0, _visibleTabs.IndexOf(property.Context.GetInt(SelectedKey)));

            using var box = new AbeBoxScope();

            // Looking at another tab is always allowed, also when the group is disabled.
            bool oldEnabled = GUI.enabled;
            GUI.enabled = true;

            int clicked = DrawToolbar(
                selected,
                _visibleTabs.Select(index => tabs[index].Name).ToArray());

            GUI.enabled = oldEnabled;

            tabs[_visibleTabs[selected]].Draw();

            // Applies to the next event, so this one keeps its controls.
            if (clicked != selected)
                property.Context.SetInt(SelectedKey, _visibleTabs[clicked]);
        }

        // Same style as the tabs in the import settings of a model.
        private static int DrawToolbar(int selected, string[] names)
        {
            GUIStyle style = "LargeButton";
            float width = names.Sum(name => style.CalcSize(new GUIContent(name)).x);

            // When they do not fit side by side, share the space equally.
            bool fits = width < EditorGUIUtility.currentViewWidth - BoxMargin;

            EditorGUILayout.BeginHorizontal();

            if (fits)
                GUILayout.FlexibleSpace();

            int clicked = GUILayout.Toolbar(
                selected,
                names,
                style,
                fits ? GUI.ToolbarButtonSize.FitToContents : GUI.ToolbarButtonSize.Fixed);

            if (fits)
                GUILayout.FlexibleSpace();

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(5f);

            return clicked;
        }
    }

    internal sealed class TabGroupDrawer : AbeGroupDrawer<TabGroupAttribute>
    {
        protected override void DrawGroupPropertyLayout(
            AbeProperty property,
            GUIContent label,
            TabGroupAttribute attribute)
        {
            DrawChildren(property);
        }
    }
}
