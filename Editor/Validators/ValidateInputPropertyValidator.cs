using System;
using System.Reflection;
using UnityEditor;

namespace AbeAttributes.Editor
{
    public sealed class ValidateInputPropertyValidator : AbeValidator<ValidateInputAttribute>
    {
        protected override void Validate(AbeProperty property, ValidateInputAttribute attribute)
        {
            object owner = property.OwnerObject;

            if (owner == null)
                return;

            MethodInfo method = AbeReflectionUtility.GetMethod(owner, attribute.CallbackName);

            if (method == null)
            {
                property.State.AddError(
                    "ValidateInput callback '" + attribute.CallbackName + "' was not found on " +
                    owner.GetType().Name + ".");

                return;
            }

            if (method.ReturnType != typeof(bool))
            {
                property.State.AddError("ValidateInput callback '" + method.Name + "' must return bool.");
                return;
            }

            ParameterInfo[] parameters = method.GetParameters();

            if (parameters.Length > 1)
            {
                property.State.AddError(
                    "ValidateInput callback '" + method.Name + "' must have zero or one parameter.");

                return;
            }

            object[] arguments = null;

            if (parameters.Length == 1)
            {
                Type parameterType = parameters[0].ParameterType;

                if (!parameterType.IsAssignableFrom(property.ValueType))
                {
                    if (!IsHandledByOtherLevel(property, parameterType))
                    {
                        property.State.AddError(
                            "ValidateInput callback '" + method.Name + "' expects " + parameterType.Name +
                            ", but property '" + property.Name + "' is " + property.ValueType.Name + ".");
                    }

                    return;
                }

                arguments = new[] { property.GetValue() };
            }
            else if (property.IsCollectionElement)
            {
                // Without a parameter the callback cannot tell elements apart, and the list
                // itself already ran it.
                return;
            }

            bool valid;

            try
            {
                valid = (bool)method.Invoke(method.IsStatic ? null : owner, arguments);
            }
            catch (Exception exception)
            {
                Exception inner = exception is TargetInvocationException && exception.InnerException != null
                    ? exception.InnerException
                    : exception;

                property.State.AddError(
                    "ValidateInput callback '" + method.Name + "' threw an exception:\n" + inner.Message);

                return;
            }

            if (!valid)
            {
                property.State.AddMessage(
                    string.IsNullOrEmpty(attribute.Message)
                        ? property.Name + " is invalid."
                        : attribute.Message,
                    MessageType.Warning);
            }
        }

        // The attribute sits on both the list and its elements. A callback that takes the
        // element type is run by the elements, one that takes the list by the list.
        private static bool IsHandledByOtherLevel(AbeProperty property, Type parameterType)
        {
            if (property.IsCollection)
            {
                Type elementType = AbeCollectionUtility.GetElementType(property.ValueType);
                return elementType != null && parameterType.IsAssignableFrom(elementType);
            }

            return property.IsCollectionElement &&
                   property.Parent != null &&
                   parameterType.IsAssignableFrom(property.Parent.ValueType);
        }
    }
}
