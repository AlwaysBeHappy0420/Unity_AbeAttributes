using System;
using System.Collections.Generic;

namespace AbeAttributes.Editor
{
    /// <summary>Runs the validators that match the attributes of a property.</summary>
    internal static class AbeValidatorProcessor
    {
        /// <summary>Adds the validation messages of the property to its state.</summary>
        public static void Validate(AbeProperty property)
        {
            Run(property, true);
        }

        /// <summary>Lets validators correct the value, for example clamp it to a range.</summary>
        public static void Constrain(AbeProperty property)
        {
            Run(property, false);
        }

        private static void Run(AbeProperty property, bool validate)
        {
            // Groups carry the attributes of the group, not of a value.
            if (property.IsGroup)
                return;

            IReadOnlyList<Attribute> attributes = property.Attributes;

            for (int i = 0; i < attributes.Count; i++)
            {
                IReadOnlyList<AbePropertyValidator> validators =
                    AbeValidatorLocator.GetValidators(attributes[i].GetType());

                for (int j = 0; j < validators.Count; j++)
                {
                    if (validate)
                        validators[j].ValidateAttribute(property, attributes[i]);
                    else
                        validators[j].ConstrainAttribute(property, attributes[i]);
                }
            }
        }
    }
}
