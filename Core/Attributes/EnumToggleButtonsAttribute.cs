using System;

namespace AbeAttributes
{
    /// <summary>
    /// Draws an enum as a row of buttons. With [Flags], several buttons can be active.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class EnumToggleButtonsAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
