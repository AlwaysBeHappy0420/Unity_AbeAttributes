using System;
using System.Collections.Generic;



#if UNITY_6000_7_OR_NEWER

#pragma warning disable UAL0013 // Property or event is not cleaned up
#pragma warning disable UAL0010 // Class is not cleaned up

#endif
namespace AbeAttributes.Editor
{
    public abstract class AbePropertyValidator
    {
        public abstract void Validate(
            AbeProperty property);
    }

    public static class ValidatorAttributeExtensions
    {
        private static readonly Dictionary<
            Type,
            AbePropertyValidator>
            ValidatorsByAttributeType =
                new Dictionary<
                    Type,
                    AbePropertyValidator>
                {
                    {
                        typeof(MinValueAttribute),
                        new MinValuePropertyValidator()
                    },
                    {
                        typeof(MaxValueAttribute),
                        new MaxValuePropertyValidator()
                    },
                    {
                        typeof(RequiredAttribute),
                        new RequiredPropertyValidator()
                    },
                    {
                        typeof(ValidateInputAttribute),
                        new ValidateInputPropertyValidator()
                    }
                };

        public static AbePropertyValidator GetValidator(
            this AbeAttribute attribute)
        {
            if (attribute == null)
            {
                return null;
            }

            ValidatorsByAttributeType.TryGetValue(
                attribute.GetType(),
                out AbePropertyValidator validator);

            return validator;
        }
    }
}