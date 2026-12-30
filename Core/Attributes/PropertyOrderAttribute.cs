using System;

namespace AbeAttributes
{
    /// <summary>
    /// Changes where a member is drawn. By default fields come first, then properties,
    /// then methods, all with order 0.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class PropertyOrderAttribute : AbeAttribute
    {
        public int Order { get; }

        /// <summary>Name of the member to follow, or null when <see cref="Order"/> is used.</summary>
        public string After { get; }

        /// <summary>Lower values are drawn first.</summary>
        public PropertyOrderAttribute(int order)
        {
            Order = order;
        }

        /// <summary>
        /// Draws the member directly after another one, for example
        /// <c>[Button, PropertyOrder(nameof(health))]</c>. If that member is inside a group,
        /// this one joins the group too.
        /// </summary>
        public PropertyOrderAttribute(string after)
        {
            After = after;
        }
    }
}
