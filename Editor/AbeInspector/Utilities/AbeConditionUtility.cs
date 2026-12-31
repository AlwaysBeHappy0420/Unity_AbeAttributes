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
        /// With several selected objects, the result must be true for all of them.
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

            foreach (UnityEngine.Object target in property.Tree.Targets)
            {
                if (target == null || AbeMemberResolver.GetOwner(property, target) == null)
                    continue;

                if (!TryEvaluateTarget(
                        property,
                        target,
                        conditions,
                        conditionOperator,
                        enumValue,
                        out bool isMet,
                        out string error))
                {
                    property.State.AddError(attributeName + ": " + error);
                    result = true;
                    return false;
                }

                result &= inverted ? !isMet : isMet;
            }

            return true;
        }

        private static bool TryEvaluateTarget(
            AbeProperty property,
            UnityEngine.Object target,
            string[] conditions,
            EConditionOperator conditionOperator,
            Enum enumValue,
            out bool result,
            out string error)
        {
            bool isAnd = conditionOperator == EConditionOperator.And;
            result = isAnd;
            error = null;

            // Every name is checked, even after the result is known, so that a typo in the
            // second condition is reported too.
            for (int i = 0; i < conditions.Length; i++)
            {
                if (!AbeMemberResolver.TryReadUpwards(property, target, conditions[i], out object value, out error))
                    return false;

                bool current = IsTrue(value, enumValue);
                result = isAnd ? result && current : result || current;
            }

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
