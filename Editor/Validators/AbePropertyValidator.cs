using System;
using System.Collections.Generic;

#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013 // Property or event is not cleaned up
#pragma warning disable UAL0010 // Class is not cleaned up

#endif
namespace AbeAttributes.Editor
{
    /// <summary>
    /// Framework side of a validator. Derive from <see cref="AbeValidator{TAttribute}"/>
    /// instead of this class.
    /// </summary>
    public abstract class AbePropertyValidator
    {
        internal abstract Type AttributeType { get; }

        internal abstract void ValidateAttribute(AbeProperty property, Attribute attribute);

        internal abstract void ConstrainAttribute(AbeProperty property, Attribute attribute);
    }

    /// <summary>
    /// Checks the value of every property that has <typeparamref name="TAttribute"/>.
    /// Subclasses are found automatically, no registration is needed.
    /// One instance serves all properties, so do not keep per-property data in fields.
    /// </summary>
    public abstract class AbeValidator<TAttribute> : AbePropertyValidator
        where TAttribute : AbeAttribute
    {
        internal sealed override Type AttributeType => typeof(TAttribute);

        internal sealed override void ValidateAttribute(AbeProperty property, Attribute attribute)
        {
            Validate(property, (TAttribute)attribute);
        }

        internal sealed override void ConstrainAttribute(AbeProperty property, Attribute attribute)
        {
            Constrain(property, (TAttribute)attribute);
        }

        /// <summary>
        /// Reports problems with <c>property.State.AddMessage</c>. Do not draw GUI here:
        /// validation also runs without an Inspector, see <see cref="AbeValidation"/>.
        /// </summary>
        protected virtual void Validate(AbeProperty property, TAttribute attribute)
        {
        }

        /// <summary>
        /// Corrects the value with <c>property.SetValue</c>. Only set it when it really
        /// changes, otherwise the object is marked as modified on every redraw.
        /// </summary>
        protected virtual void Constrain(AbeProperty property, TAttribute attribute)
        {
        }
    }

    internal static class AbeValidatorLocator
    {
        private static readonly Dictionary<Type, List<AbePropertyValidator>> Cache =
            new Dictionary<Type, List<AbePropertyValidator>>();

        private static List<AbePropertyValidator> _all;

        public static IReadOnlyList<AbePropertyValidator> GetValidators(Type attributeType)
        {
            if (Cache.TryGetValue(attributeType, out List<AbePropertyValidator> cached))
                return cached;

            _all ??= CreateAll();

            List<AbePropertyValidator> result = new List<AbePropertyValidator>();

            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].AttributeType.IsAssignableFrom(attributeType))
                    result.Add(_all[i]);
            }

            Cache[attributeType] = result;
            return result;
        }

        private static List<AbePropertyValidator> CreateAll()
        {
            List<Type> types = AbeTypeScanner.FindConcreteTypes<AbePropertyValidator>();
            types.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));

            List<AbePropertyValidator> result = new List<AbePropertyValidator>();

            for (int i = 0; i < types.Count; i++)
                result.Add((AbePropertyValidator)Activator.CreateInstance(types[i]));

            return result;
        }
    }
}
