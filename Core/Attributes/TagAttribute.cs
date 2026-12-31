using System;

namespace AbeAttributes
{
    /// <summary>
    /// Picks a tag. Use it on a string.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class TagAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
