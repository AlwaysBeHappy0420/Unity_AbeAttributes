using System;

namespace AbeAttributes
{
    /// <summary>
    /// Lets you pick the class of a [SerializeReference] field, for example every class that
    /// implements the interface of the field. The classes need [Serializable] and a
    /// constructor without parameters.
    /// <code>[SerializeReference, SubclassSelector] private IEffect effect;</code>
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class SubclassSelectorAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
