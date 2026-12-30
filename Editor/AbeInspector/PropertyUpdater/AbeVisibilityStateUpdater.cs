using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class AbeVisibilityStateUpdater : AbeStateUpdater
    {
        public override void Update(AbeProperty property)
        {
            if (property.IsHiddenInInspector)
                property.State.SetVisible(false);

            UpdateShowIf(property);
            UpdateHideIn(property);

            // The member that opens a group carries the group attribute as well, so only
            // the group itself evaluates it.
            if (property.IsGroup)
                UpdateGroup(property);
        }

        private static void UpdateShowIf(AbeProperty property)
        {
            ShowIfAttributeBase attribute = property.GetAttribute<ShowIfAttributeBase>();

            if (attribute == null)
                return;

            if (AbeConditionUtility.TryEvaluate(
                    property,
                    attribute is HideIfAttribute ? "HideIf" : "ShowIf",
                    attribute.Conditions,
                    attribute.ConditionOperator,
                    attribute.Inverted,
                    attribute.EnumValue,
                    out bool visible))
            {
                property.State.SetVisible(visible);
            }
        }

        private static void UpdateHideIn(AbeProperty property)
        {
            HideInAttribute attribute = property.GetAttribute<HideInAttribute>();

            if (attribute == null)
                return;

            bool hide = attribute.Mode == HideInMode.PlayMode
                ? Application.isPlaying
                : !Application.isPlaying;

            property.State.SetVisible(!hide);
        }

        private static void UpdateGroup(AbeProperty property)
        {
            AbeGroupAttribute attribute = property.GetAttribute<AbeGroupAttribute>();

            if (attribute == null || string.IsNullOrEmpty(attribute.ShowIf))
                return;

            if (AbeConditionUtility.TryEvaluate(
                    property,
                    "ShowIf of group '" + attribute.Name + "'",
                    new[] { attribute.ShowIf },
                    EConditionOperator.And,
                    false,
                    null,
                    out bool visible))
            {
                property.State.SetVisible(visible);
            }
        }
    }
}
