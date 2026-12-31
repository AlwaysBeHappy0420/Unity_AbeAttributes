using System;

namespace AbeAttributes
{
    /// <summary>
    /// Picks a scene of the Build Settings. A string stores the name, an int the build index.
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class SceneAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;
    }
}
