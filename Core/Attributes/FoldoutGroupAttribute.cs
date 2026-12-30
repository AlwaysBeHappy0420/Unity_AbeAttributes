using System;

namespace AbeAttributes
{
    /// <summary>
    /// Opens a collapsible group. Close it with <see cref="GroupEndAttribute"/>.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method,
        AllowMultiple = true)]
    public sealed class FoldoutGroupAttribute : AbeGroupAttribute
    {
        /// <summary>Whether the group is open the first time it is shown.</summary>
        public bool Expanded { get; }

        public FoldoutGroupAttribute(string name, bool expanded = false)
        {
            Name = string.IsNullOrEmpty(name) ? "Group" : name;
            Expanded = expanded;
        }
    }
}
