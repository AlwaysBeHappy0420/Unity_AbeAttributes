using System;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class RequiredPropertyValidator : AbeValidator<RequiredAttribute>
    {
        protected override void Validate(AbeProperty property, RequiredAttribute attribute)
        {
            object value = property.GetValue();

            if (IsMissing(value))
            {
                property.State.AddError(
                    string.IsNullOrEmpty(attribute.Message)
                        ? property.Name + " is required"
                        : attribute.Message);

                return;
            }

            // On a list the types are checked for each element.
            if (!attribute.HasRequiredTypes || property.IsCollection)
                return;

            GameObject gameObject = GetGameObject(value);

            if (gameObject == null)
            {
                property.State.AddMessage(
                    "Required type validation requires a GameObject or Component",
                    MessageType.Warning);

                return;
            }

            foreach (Type requiredType in attribute.RequiredTypes)
            {
                if (requiredType == null || gameObject.GetComponent(requiredType) != null)
                    continue;

                property.State.AddError(
                    property.Name + " must have \"" + requiredType.FullName + "\" or derived type");
            }
        }

        private static bool IsMissing(object value)
        {
            if (value is UnityEngine.Object unityObject)
                return unityObject == null;

            // Unity never stores null for a string, so an empty one counts as missing.
            if (value is string text)
                return text.Length == 0;

            return value == null;
        }

        private static GameObject GetGameObject(object value)
        {
            if (value is GameObject gameObject)
                return gameObject;

            return value is Component component ? component.gameObject : null;
        }
    }
}
