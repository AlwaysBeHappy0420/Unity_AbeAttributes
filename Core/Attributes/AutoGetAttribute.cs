using System;

namespace AbeAttributes
{
    public enum AutoGetSource
    {
        /// <summary>Components on the same GameObject.</summary>
        Self,

        /// <summary>The same GameObject and everything below it.</summary>
        Children,

        /// <summary>The same GameObject and everything above it.</summary>
        Parent,

        /// <summary>Everything in the same scene. Does nothing for prefabs.</summary>
        Scene
    }

    /// <summary>
    /// Fills an empty component field, array or list in the editor, so that you do not have to
    /// drag the reference. A value that is already there is never replaced.
    ///
    /// This happens when the object is shown in the Inspector. For objects that nobody opened,
    /// use Tools > AbeAttributes > Fill AutoGet. Nothing is searched at runtime.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class AutoGetAttribute : AbeAttribute
    {
        public AutoGetSource Source { get; }

        /// <summary>Also finds components of inactive GameObjects.</summary>
        public bool IncludeInactive { get; set; } = true;

        public AutoGetAttribute(AutoGetSource source = AutoGetSource.Self)
        {
            Source = source;
        }
    }
}
