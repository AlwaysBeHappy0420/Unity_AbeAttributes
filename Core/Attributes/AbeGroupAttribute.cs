namespace AbeAttributes
{
    /// <summary>
    /// Base class of every attribute that opens a group.
    /// The member that carries it becomes the first child of the group and the group
    /// stays open until a member with <see cref="GroupEndAttribute"/>.
    ///
    /// To add your own group style, derive from this class and write an
    /// <c>AbeGroupDrawer&lt;TYourAttribute&gt;</c> in an Editor assembly.
    /// </summary>
    public abstract class AbeGroupAttribute : AbeAttribute
    {
        public string Name { get; protected set; }

        /// <summary>Optional bool field, property or method that shows the whole group.</summary>
        public string ShowIf { get; set; }
    }
}
