using System;

namespace AbeAttributes
{
    /// <summary>
    /// Starts a tab. The next TabGroup starts the next tab, and <see cref="GroupEndAttribute"/>
    /// ends the whole tab bar.
    /// <code>
    /// [TabGroup("Combat")] public int attack;
    /// public int defense;
    /// [TabGroup("Look")] public Color color;
    /// [GroupEnd] public Material material;
    /// </code>
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method,
        AllowMultiple = true)]
    public sealed class TabGroupAttribute : AbeGroupAttribute
    {
        public TabGroupAttribute(string name)
        {
            Name = string.IsNullOrEmpty(name) ? "Tab" : name;
        }
    }
}
