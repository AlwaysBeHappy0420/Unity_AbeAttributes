using System;

namespace AbeAttributes
{
    /// <summary>Shows an error when an asset is assigned instead of a scene object.</summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class SceneObjectsOnlyAttribute : AbeAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
