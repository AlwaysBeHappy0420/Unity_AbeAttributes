namespace AbeAttributes.Editor
{
    public sealed class MinValuePropertyValidator : AbeValidator<MinValueAttribute>
    {
        protected override void Validate(AbeProperty property, MinValueAttribute attribute)
        {
            AbeNumericLimitUtility.Validate(property, "MinValue", attribute.MinValue, attribute.MinValueName);
        }

        protected override void Constrain(AbeProperty property, MinValueAttribute attribute)
        {
            AbeNumericLimitUtility.Constrain(property, attribute.MinValue, attribute.MinValueName, true);
        }
    }
}
