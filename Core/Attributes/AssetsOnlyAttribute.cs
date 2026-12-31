using System;

namespace AbeAttributes
{
    /// <summary>Only accepts assets, such as prefabs, and no objects from a scene.</summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class AssetsOnlyAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
