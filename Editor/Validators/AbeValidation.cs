using System.Collections.Generic;
using UnityEditor;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Runs the validators without an Inspector, for example from a build script or a test.
    /// </summary>
    public static class AbeValidation
    {
        /// <summary>
        /// Returns every message of the serialized properties of one object. Hidden
        /// properties are skipped, as in the Inspector. Nothing is modified.
        /// </summary>
        public static List<AbeValidationIssue> Validate(UnityEngine.Object target)
        {
            List<AbeValidationIssue> issues = new List<AbeValidationIssue>();

            if (target == null || !AbeTypeUsage.NeedsAbe(target.GetType()))
                return issues;

            using (SerializedObject serializedObject = new SerializedObject(target))
            using (AbePropertyTree tree = new AbePropertyTree(serializedObject))
                Collect(tree, tree.RootProperties, issues);

            return issues;
        }

        private static void Collect(
            AbePropertyTree tree,
            IReadOnlyList<AbeProperty> properties,
            List<AbeValidationIssue> issues)
        {
            for (int i = 0; i < properties.Count; i++)
            {
                AbeProperty property = properties[i];

                if (property.Kind != AbePropertyKind.Serialized && !property.IsGroup)
                    continue;

                tree.UpdateState(property);

                if (!property.State.Visible)
                    continue;

                AbeValidatorProcessor.Validate(property);

                for (int j = 0; j < property.State.Messages.Count; j++)
                {
                    issues.Add(new AbeValidationIssue(
                        tree.Target,
                        property.IsGroup ? property.Name : property.SerializedProperty.propertyPath,
                        property.State.Messages[j]));
                }

                if (property.IsGroup || property.DrawsAbeChildren && !property.IsCyclicReference)
                    Collect(tree, property.Children, issues);
            }
        }
    }

    public readonly struct AbeValidationIssue
    {
        public UnityEngine.Object Target { get; }

        public string PropertyPath { get; }

        public AbeMessage Message { get; }

        public AbeValidationIssue(UnityEngine.Object target, string propertyPath, AbeMessage message)
        {
            Target = target;
            PropertyPath = propertyPath;
            Message = message;
        }

        public override string ToString()
        {
            return PropertyPath + " - " + Message;
        }
    }
}
