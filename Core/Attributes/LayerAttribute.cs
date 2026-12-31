using System;

namespace AbeAttributes
{
    /// <summary>
    /// Picks a single layer. A string stores the name, an int the layer number.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class LayerAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
