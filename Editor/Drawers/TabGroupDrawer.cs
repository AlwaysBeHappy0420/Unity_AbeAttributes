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

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // Looking at another tab is always allowed, also when the group is disabled.
            bool oldEnabled = GUI.enabled;
            GUI.enabled = true;

            int clicked = GUILayout.Toolbar(
                selected,
                _visibleTabs.Select(index => tabs[index].Name).ToArray());

            GUI.enabled = oldEnabled;

            tabs[_visibleTabs[selected]].Draw();
            EditorGUILayout.EndVertical();

            // Applies to the next event, so this one keeps its controls.
            if (clicked != selected)
                property.Context.SetInt(SelectedKey, _visibleTabs[clicked]);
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
