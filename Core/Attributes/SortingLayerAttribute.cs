using System;

namespace AbeAttributes
{
    /// <summary>
    /// Picks a sorting layer. A string stores the name, an int the ID.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class SortingLayerAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
