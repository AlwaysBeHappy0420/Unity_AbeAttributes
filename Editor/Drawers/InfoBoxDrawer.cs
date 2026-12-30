using System;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    [AbeDrawerPriority(75)]
    public sealed class InfoBoxDrawer : AbeAttributeDrawer<InfoBoxAttribute>
    {
        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            InfoBoxAttribute attribute)
        {
            // One drawer handles all boxes of the member.
            foreach (Attribute current in property.Attributes)
            {
                if (current is InfoBoxAttribute infoBox)
                    DrawBox(property, infoBox);
            }

            CallNextDrawer(property, label);
        }

        private static void DrawBox(AbeProperty property, InfoBoxAttribute attribute)
        {
            if (!string.IsNullOrEmpty(attribute.VisibleIf))
            {
                if (!AbeMemberResolver.TryRead(
                        property.OwnerObject,
                        attribute.VisibleIf,
                        out object visible,
                        out string conditionError))
                {
                    EditorGUILayout.HelpBox("InfoBox: " + conditionError, MessageType.Error);
                    return;
                }

                if (!(visible is bool isVisible) || !isVisible)
                    return;
            }

            string message = attribute.Message ?? string.Empty;

            if (message.StartsWith("$", StringComparison.Ordinal))
            {
                if (!AbeMemberResolver.TryRead(
                        property.OwnerObject,
                        message.Substring(1),
                        out object text,
                        out string messageError))
                {
                    EditorGUILayout.HelpBox("InfoBox: " + messageError, MessageType.Error);
                    return;
                }

                message = text?.ToString() ?? string.Empty;
            }

            EditorGUILayout.HelpBox(message, GetMessageType(attribute.Type));
        }

        private static MessageType GetMessageType(InfoMessageType type)
        {
            switch (type)
            {
                case InfoMessageType.Info:
                    return MessageType.Info;

                case InfoMessageType.Warning:
                    return MessageType.Warning;

                case InfoMessageType.Error:
                    return MessageType.Error;

                default:
                    return MessageType.None;
            }
        }
    }
}
