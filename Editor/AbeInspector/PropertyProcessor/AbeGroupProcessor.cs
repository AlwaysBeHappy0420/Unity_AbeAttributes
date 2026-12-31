using System;
using System.Collections.Generic;
using System.Linq;

namespace AbeAttributes.Editor
{
    public sealed class AbeGroupProcessor
        : AbePropertyProcessor
    {
        private sealed class GroupContext
        {
            public AbeProperty Group;

            public bool IsTab =>
                Group.HasAttribute<TabGroupAttribute>();

            public bool IsTabBar =>
                Group.HasAttribute<AbeTabBarAttribute>();
        }

        public override void Process(
            AbePropertyTree tree,
            List<AbeProperty> properties)
        {
            if (properties == null ||
                properties.Count == 0)
            {
                return;
            }

            List<AbeProperty> result =
                new List<AbeProperty>(
                    properties.Count);

            Stack<GroupContext> groupStack =
                new Stack<GroupContext>();

            for (int i = 0;
                 i < properties.Count;
                 i++)
            {
                AbeProperty property =
                    properties[i];

                if (property == null)
                {
                    continue;
                }

                AbeGroupAttribute[] starts =
                    property.Attributes
                        .OfType<AbeGroupAttribute>()
                        .ToArray();

                int endCount =
                    property.Attributes
                        .OfType<GroupEndAttribute>()
                        .Count();

                // ========================================================
                // Start Groups
                //
                // GroupStart is processed BEFORE the current property is
                // added, therefore the current property becomes the first
                // child of the new group.
                // ========================================================

                for (int startIndex = 0;
                     startIndex < starts.Length;
                     startIndex++)
                {
                    AbeGroupAttribute start =
                        starts[startIndex];

                    // A tab ends where the next one starts, and both share one bar.
                    if (start is TabGroupAttribute)
                    {
                        if (groupStack.Count > 0 &&
                            groupStack.Peek().IsTab)
                        {
                            groupStack.Pop();
                        }

                        if (groupStack.Count == 0 ||
                            !groupStack.Peek().IsTabBar)
                        {
                            OpenTabBar(
                                tree,
                                property,
                                startIndex,
                                groupStack,
                                result);
                        }
                    }

                    string structureKey =
                        BuildGroupStructureKey(
                            property,
                            start,
                            startIndex);

                    AbeProperty group =
                        AbeProperty.CreateGroup(
                            tree,
                            start,
                            structureKey,
                            property);

                    // Nested group
                    if (groupStack.Count > 0)
                    {
                        groupStack
                            .Peek()
                            .Group
                            .AddChild(group);
                    }
                    else
                    {
                        result.Add(group);
                    }

                    groupStack.Push(
                        new GroupContext
                        {
                            Group = group
                        });
                }

                // ========================================================
                // Current Property
                //
                // If a group is active, this property belongs to the
                // deepest active group.
                // ========================================================

                if (groupStack.Count > 0)
                {
                    groupStack
                        .Peek()
                        .Group
                        .AddChild(property);
                }
                else
                {
                    result.Add(property);
                }

                // ========================================================
                // End Groups
                //
                // GroupEnd belongs to the current property, so the current
                // property has already been added before ending the group.
                // ========================================================

                for (int endIndex = 0;
                     endIndex < endCount;
                     endIndex++)
                {
                    if (groupStack.Count == 0)
                    {
                        // No group to close.
                        // Ignore invalid GroupEnd safely.
                        continue;
                    }

                    bool closesTabBar =
                        groupStack.Pop().IsTab;

                    if (closesTabBar)
                    {
                        groupStack.Pop();
                    }
                }
            }

            // ============================================================
            // Replace original property list
            // ============================================================

            properties.Clear();

            properties.AddRange(result);
        }

        private static void OpenTabBar(
            AbePropertyTree tree,
            AbeProperty firstMember,
            int index,
            Stack<GroupContext> groupStack,
            List<AbeProperty> result)
        {
            AbeTabBarAttribute attribute =
                new AbeTabBarAttribute();

            AbeProperty bar =
                AbeProperty.CreateGroup(
                    tree,
                    attribute,
                    BuildGroupStructureKey(
                        firstMember,
                        attribute,
                        index),
                    firstMember);

            if (groupStack.Count > 0)
            {
                groupStack
                    .Peek()
                    .Group
                    .AddChild(bar);
            }
            else
            {
                result.Add(bar);
            }

            groupStack.Push(
                new GroupContext
                {
                    Group = bar
                });
        }

        private static string BuildGroupStructureKey(
            AbeProperty property,
            AbeGroupAttribute attribute,
            int index)
        {
            return "group:"
                   + property.StructureKey
                   + ":"
                   + attribute.Name
                   + ":"
                   + index;
        }
    }
}