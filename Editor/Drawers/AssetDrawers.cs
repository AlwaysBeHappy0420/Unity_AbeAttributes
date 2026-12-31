using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class AssetsOnlyDrawer : AbeAttributeDrawer<AssetsOnlyAttribute>
    {
        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            AssetsOnlyAttribute attribute)
        {
            if (property.IsCollection || !AbeAssetField.IsObjectField(property))
            {
                CallNextDrawer(property, label);
                return;
            }

            using (var scope = new AbePropertyScope(property, label))
                AbeAssetField.Draw(EditorGUILayout.GetControlRect(), scope.Label, property);
        }
    }

    public sealed class AssetSelectorDrawer : AbeAttributeDrawer<AssetSelectorAttribute>
    {
        private const float ButtonWidth = 20f;

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            AssetSelectorAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            if (!AbeAssetField.IsObjectField(property))
            {
                EditorGUILayout.HelpBox("AssetSelector can be used only on asset fields.", MessageType.Warning);
                CallNextDrawer(property, label);
                return;
            }

            using (var scope = new AbePropertyScope(property, label))
            {
                Rect rect = EditorGUILayout.GetControlRect();
                Rect buttonRect = new Rect(rect.xMax - ButtonWidth, rect.y, ButtonWidth, rect.height);

                rect.width -= ButtonWidth + 2f;
                AbeAssetField.Draw(rect, scope.Label, property);

                GUIContent button = new GUIContent(string.Empty, "Choose from the matching assets");

                if (EditorGUI.DropdownButton(buttonRect, button, FocusType.Passive))
                    ShowAssets(buttonRect, property, attribute);
            }
        }

        private static void ShowAssets(Rect rect, AbeProperty property, AssetSelectorAttribute attribute)
        {
            if (!AbeAssetFinder.TryFind(property, attribute, out List<AbeAssetFinder.Result> assets, out string error))
            {
                Debug.LogWarning("AssetSelector on '" + property.Name + "': " + error, property.Tree.Target);
                AbeSearchDropdown.Show(rect, "Error", new[] { error.Replace('/', '\u2215') }, index => { });
                return;
            }

            List<string> labels = new List<string> { "None" };
            labels.AddRange(assets.Select(asset => asset.Label));

            AbeSearchDropdown.Show(
                rect,
                assets.Count == 0 ? "No matching assets" : assets.Count + " assets",
                labels,
                index => property.Tree.ApplyChange(
                    () => property.SetValue(index == 0 ? null : assets[index - 1].Load())));
        }
    }

    internal static class AbeAssetField
    {
        public static bool IsObjectField(AbeProperty property)
        {
            return property.ValueType != null &&
                   typeof(UnityEngine.Object).IsAssignableFrom(property.ValueType);
        }

        public static void Draw(Rect rect, GUIContent label, AbeProperty property)
        {
            using (new EditorGUI.DisabledScope(!property.CanWrite))
            {
                EditorGUI.BeginChangeCheck();

                UnityEngine.Object value = EditorGUI.ObjectField(
                    rect,
                    label,
                    property.GetValue() as UnityEngine.Object,
                    property.ValueType,
                    false);

                if (EditorGUI.EndChangeCheck())
                    property.SetValue(value);
            }
        }
    }
}
