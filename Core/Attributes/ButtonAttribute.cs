using System;

namespace AbeAttributes
{
    public enum ButtonMode
    {
        Always,
        EditMode,
        PlayMode
    }

    /// <summary>
    /// Draws a method as an Inspector button. Parameters are drawn as editable fields.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class ButtonAttribute : AbeAttribute
    {
        public string Label { get; }

        /// <summary>Button height in pixels. 0 uses the default line height.</summary>
        public float Height { get; set; }

        /// <summary>When the button can be clicked.</summary>
        public ButtonMode Mode { get; set; }

        public ButtonAttribute()
        {
        }

        public ButtonAttribute(string label)
        {
            Label = label;
        }
    }
}
