using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>Calls the OnValueChanged methods of a property.</summary>
    internal static class AbeValueChangedInvoker
    {
        public static void Invoke(AbeProperty property)
        {
            UnityEngine.Object[] targets = property.Tree.Targets;
            bool undoRecorded = false;

            foreach (Attribute attribute in property.Attributes)
            {
                if (!(attribute is OnValueChangedAttribute callback))
                    continue;

                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == null)
                        continue;

                    object owner = property.ResolveOwner(targets[i]);

                    if (owner == null ||
                        !TryGetCallback(owner, callback, property.ValueType, out MethodInfo method, out _))
                    {
                        continue;
                    }

                    // The callback usually changes other fields of the same object.
                    if (!undoRecorded)
                    {
                        Undo.RecordObjects(targets, "Change " + property.Name);
                        undoRecorded = true;
                    }

                    object[] arguments = method.GetParameters().Length == 0
                        ? null
                        : new[] { property.ValueEntry.GetValueForTarget(targets[i]) };

                    try
                    {
                        method.Invoke(method.IsStatic ? null : owner, arguments);
                    }
                    catch (TargetInvocationException exception)
                    {
                        Debug.LogException(exception.InnerException ?? exception, targets[i]);
                    }
                }
            }
        }

        public static bool TryGetCallback(
            object owner,
            OnValueChangedAttribute attribute,
            Type valueType,
            out MethodInfo method,
            out string error)
        {
            method = AbeMemberScanner.GetMethod(owner.GetType(), attribute.CallbackName);
            error = null;

            if (method == null)
            {
                error = "OnValueChanged callback '" + attribute.CallbackName + "' was not found on " +
                        owner.GetType().Name + ".";

                return false;
            }

            ParameterInfo[] parameters = method.GetParameters();

            if (parameters.Length == 0 ||
                parameters.Length == 1 && parameters[0].ParameterType.IsAssignableFrom(valueType))
            {
                return true;
            }

            error = "OnValueChanged callback '" + attribute.CallbackName +
                    "' must have no parameters, or one parameter of type " + valueType.Name + ".";

            return false;
        }
    }
}
