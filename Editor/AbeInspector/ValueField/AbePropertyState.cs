using System.Collections.Generic;
using UnityEditor;

namespace AbeAttributes.Editor
{
    public sealed class AbePropertyState
    {
        private readonly List<AbeMessage> _messages = new List<AbeMessage>();

        public bool Visible { get; private set; } = true;

        public bool Enabled { get; private set; } = true;

        public bool HasMultipleDifferentValues { get; internal set; }

        /// <summary>Validation results and configuration errors, drawn above the property.</summary>
        public IReadOnlyList<AbeMessage> Messages => _messages;

        public void Reset()
        {
            Visible = true;
            Enabled = true;
            HasMultipleDifferentValues = false;
            _messages.Clear();
        }

        public void SetVisible(bool value)
        {
            Visible &= value;
        }

        public void SetEnabled(bool value)
        {
            Enabled &= value;
        }

        public void AddError(string message)
        {
            AddMessage(message, MessageType.Error);
        }

        public void AddMessage(string message, MessageType type)
        {
            _messages.Add(new AbeMessage(message, type));
        }
    }

    public readonly struct AbeMessage
    {
        public string Text { get; }

        public MessageType Type { get; }

        public AbeMessage(string text, MessageType type)
        {
            Text = text;
            Type = type;
        }

        public override string ToString()
        {
            return Type + ": " + Text;
        }
    }
}
