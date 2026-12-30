namespace AbeAttributes.Editor
{
    public sealed class MaxValuePropertyValidator : AbeValidator<MaxValueAttribute>
    {
        protected override void Validate(AbeProperty property, MaxValueAttribute attribute)
        {
            AbeNumericLimitUtility.Validate(property, "MaxValue", attribute.MaxValue, attribute.MaxValueName);
        }

        protected override void Constrain(AbeProperty property, MaxValueAttribute attribute)
        {
            AbeNumericLimitUtility.Constrain(property, attribute.MaxValue, attribute.MaxValueName, false);
        }
    }
}
