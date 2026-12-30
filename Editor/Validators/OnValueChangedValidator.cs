namespace AbeAttributes.Editor
{
    /// <summary>Reports an OnValueChanged callback that could never be called.</summary>
    public sealed class OnValueChangedValidator : AbeValidator<OnValueChangedAttribute>
    {
        protected override void Validate(AbeProperty property, OnValueChangedAttribute attribute)
        {
            object owner = property.OwnerObject;

            if (owner != null &&
                !AbeValueChangedInvoker.TryGetCallback(owner, attribute, property.ValueType, out _, out string error))
            {
                property.State.AddError(error);
            }
        }
    }
}
