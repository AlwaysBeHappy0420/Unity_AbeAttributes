namespace AbeAttributes.Editor
{
    public sealed class AbeEnableStateUpdater : AbeStateUpdater
    {
        public override void Update(AbeProperty property)
        {
            Evaluate(property, property.GetAttribute<EnableIfAttribute>(), "EnableIf");
            Evaluate(property, property.GetAttribute<DisableIfAttribute>(), "DisableIf");
        }

        private static void Evaluate(AbeProperty property, EnableIfAttributeBase attribute, string attributeName)
        {
            if (attribute == null)
                return;

            if (AbeConditionUtility.TryEvaluate(
                    property,
                    attributeName,
                    attribute.Conditions,
                    attribute.ConditionOperator,
                    attribute.Inverted,
                    attribute.EnumValue,
                    out bool enabled))
            {
                property.State.SetEnabled(enabled);
            }
        }
    }
}
