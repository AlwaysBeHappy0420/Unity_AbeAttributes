using System;

namespace AbeAttributes
{
    /// <summary>
    /// Adds a foldout to an object field that shows the Inspector of the referenced object,
    /// for example a ScriptableObject.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class InlineEditorAttribute : AbeAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
