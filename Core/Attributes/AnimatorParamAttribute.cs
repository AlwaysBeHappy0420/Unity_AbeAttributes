using System;

namespace AbeAttributes
{
    /// <summary>
    /// Picks a parameter of an Animator. A string stores the name, an int the hash.
    /// <code>[AnimatorParam(nameof(animator))] public string speedParameter;</code>
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class AnimatorParamAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;

        /// <summary>Member that returns the Animator or its controller.</summary>
        public string AnimatorName { get; }

        public AnimatorParamAttribute(string animatorName)
        {
            AnimatorName = animatorName;
        }
    }
}
