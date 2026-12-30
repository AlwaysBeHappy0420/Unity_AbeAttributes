using System;

namespace AbeAttributes
{
    public enum InfoMessageType
    {
        None,
        Info,
        Warning,
        Error
    }

    /// <summary>
    /// Draws a message box above the member.
    /// Start the message with "$" to read it from a member, for example "$GetHint".
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method,
        AllowMultiple = true,
        Inherited = true)]
    public sealed class InfoBoxAttribute : AbeAttribute
    {
        public string Message { get; }

        public InfoMessageType Type { get; }

        /// <summary>Optional bool field, property or method that shows the box.</summary>
        public string VisibleIf { get; set; }

        public InfoBoxAttribute(string message, InfoMessageType type = InfoMessageType.Info)
        {
            Message = message;
            Type = type;
        }
    }
}
