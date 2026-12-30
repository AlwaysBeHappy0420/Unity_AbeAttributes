using System;

namespace AbeAttributes
{
    /// <summary>
    /// Shows a field or property that Unity does not serialize.
    /// It only affects display: the value is not saved.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class ShowInInspectorAttribute : AbeAttribute
    {
    }
}
