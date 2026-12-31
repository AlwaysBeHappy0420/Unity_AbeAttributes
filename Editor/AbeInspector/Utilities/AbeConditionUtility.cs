using System;

namespace AbeAttributes.Editor
{
    internal static class AbeConditionUtility
    {
        /// <summary>
        /// Evaluates a condition and records the result on the property state.
        /// Members are looked up on the object that declares the property first, then on
        /// each object around it. An element of a list can depend on the list owner.
        /// When a condition cannot be read, the property keeps its state and shows an
        /// error, so a typo never makes a field disappear.
        /// </summary>
        public static bool TryEvaluate(
            AbeProperty property,
            string attributeName,
            string[] conditions,
            EConditionOperator conditionOperator,
            bool inverted,
            Enum enumValue,
            out bool result)
        {
            result = true;

            if (conditions == null || conditions.Length == 0)
                return false;

            if (property.OwnerObject == null)
                return false;

            bool isAnd = conditionOperator == EConditionOperator.And;
            bool combined = isAnd;

            // Every name is checked, even after the result is known, so that a typo in the
            // second condition is reported too.
            for (int i = 0; i < conditions.Length; i++)
            {
                if (!AbeMemberResolver.TryReadUpwards(property, conditions[i], out object value, out string error))
                {
                    property.State.AddError(attributeName + ": " + error);
                    return false;
                }

                bool current = IsTrue(value, enumValue);
                combined = isAnd ? combined && current : combined || current;
            }

            result = inverted ? !combined : combined;
            return true;
        }

        internal static bool IsTrue(object value, Enum enumValue)
        {
            if (enumValue != null)
                return enumValue.Equals(value);

            if (value is bool boolValue)
                return boolValue;

            // A destroyed or unassigned Unity object is not null for C#.
            if (value is UnityEngine.Object unityObject)
                return unityObject != null;

            return value != null;
        }
    }
}
