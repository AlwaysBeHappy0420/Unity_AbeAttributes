using System.Collections.Generic;
using System.Linq;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Applies PropertyOrder. It runs before the group processor, so a member can be moved
    /// into a group.
    /// </summary>
    [AbeProcessorPriority(100)]
    public sealed class AbeOrderProcessor : AbePropertyProcessor
    {
        public override void Process(AbePropertyTree tree, List<AbeProperty> properties)
        {
            if (!properties.Any(property => property.HasAttribute<PropertyOrderAttribute>()))
                return;

            // OrderBy is stable, so members with the same order stay as they are.
            List<AbeProperty> sorted = properties.OrderBy(GetOrder).ToList();

            // Several members can follow the same one. Going through them in order and
            // inserting behind the previous follower keeps their own order.
            Dictionary<string, AbeProperty> lastFollower = new Dictionary<string, AbeProperty>();

            foreach (AbeProperty property in sorted.ToArray())
            {
                string after = property.GetAttribute<PropertyOrderAttribute>()?.After;

                if (string.IsNullOrEmpty(after))
                    continue;

                if (!lastFollower.TryGetValue(after, out AbeProperty anchor))
                    anchor = sorted.Find(other => IsNamed(other, after));

                if (anchor == null || anchor == property)
                    continue;

                sorted.Remove(property);
                sorted.Insert(sorted.IndexOf(anchor) + 1, property);
                lastFollower[after] = property;
            }

            properties.Clear();
            properties.AddRange(sorted);
        }

        private static int GetOrder(AbeProperty property)
        {
            // The script reference always stays on top.
            if (property.SerializedProperty?.propertyPath == "m_Script")
                return int.MinValue;

            return property.GetAttribute<PropertyOrderAttribute>()?.Order ?? 0;
        }

        private static bool IsNamed(AbeProperty property, string name)
        {
            return property.Name == name ||
                   property.Name == "<" + name + ">k__BackingField";
        }
    }
}
