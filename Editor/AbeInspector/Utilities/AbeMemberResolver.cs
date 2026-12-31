using System;
using System.Reflection;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Reads a member that an attribute names, such as the condition of ShowIf or the
    /// value list of Dropdown, and explains what went wrong when it cannot.
    /// </summary>
    internal static class AbeMemberResolver
    {
        /// <summary>Reads a field, property or parameterless method of one object.</summary>
        public static bool TryRead(object owner, string name, out object value, out string error)
        {
            value = null;

            if (owner == null)
            {
                error = "The object that contains '" + name + "' is null.";
                return false;
            }

            if (string.IsNullOrEmpty(name))
            {
                error = "The member name is empty.";
                return false;
            }

            if (!CanRead(owner, name))
            {
                error = "'" + name + "' was not found on " + owner.GetType().Name +
                        ". Use a field, a property or a method without parameters.";
                return false;
            }

            try
            {
                error = null;
                return AbeMemberAccessor.TryGetMemberValue(owner, name, out value, out _);
            }
            catch (TargetInvocationException exception)
            {
                Exception inner = exception.InnerException ?? exception;
                error = "'" + name + "' threw " + inner.GetType().Name + ": " + inner.Message;
                return false;
            }
        }

        /// <summary>
        /// Looks at the object that declares the property first, then at each object
        /// around it up to the inspected target.
        /// </summary>
        public static bool TryReadUpwards(AbeProperty property, string name, out object value, out string error)
        {
            object previous = null;

            for (AbeProperty current = property; current != null; current = current.Parent)
            {
                object owner = current.OwnerObject;

                if (owner == null || ReferenceEquals(owner, previous))
                    continue;

                previous = owner;

                if (CanRead(owner, name))
                    return TryRead(owner, name, out value, out error);
            }

            // Not found anywhere. Report the type that the user wrote the attribute in.
            return TryRead(property.OwnerObject ?? property.Tree.Target, name, out value, out error);
        }

        private static bool CanRead(object owner, string name)
        {
            Type type = owner.GetType();

            if (AbeMemberScanner.FindFieldOrProperty(type, name) != null)
                return true;

            MethodInfo method = AbeMemberScanner.GetMethod(type, name);
            return method != null && method.GetParameters().Length == 0;
        }
    }
}
