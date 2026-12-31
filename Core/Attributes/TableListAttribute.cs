using System;

namespace AbeAttributes
{
    /// <summary>Draws a list of classes or structs as a table with one row per element.</summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class TableListAttribute : AbeAttribute
    {
    }
}
