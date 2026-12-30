using System.Linq;
using NUnit.Framework;

namespace AbeAttributes.Editor.Tests
{
    public sealed class LayoutTests : AbeTestBase
    {
        [Test]
        public void OrderAndGroupsAreApplied()
        {
            string[] names = CreateTree(Create<LayoutObject>())
                .RootProperties
                .Select(property => property.Name)
                .ToArray();

            CollectionAssert.AreEqual(
                new[]
                {
                    "Script", "first", "Stats", "Advanced", "Mine", "clicks", "hiddenCounter", "Doubled"
                },
                names);
        }

        [Test]
        public void AMemberCanJoinTheGroupOfAnotherOne()
        {
            AbeProperty stats = CreateTree(Create<LayoutObject>())
                .RootProperties
                .Single(property => property.IsGroup && property.Name == "Stats");

            CollectionAssert.AreEqual(
                new[] { "health", "HealButton", "Damage", "mana" },
                stats.Children.Select(child => child.Name));

            Assert.AreEqual(
                GroupStyle.Horizontal,
                stats.GetAttribute<GroupStartAttribute>().Style);
        }

        [Test]
        public void ButtonsRunAfterTheEvent()
        {
            LayoutObject target = Create<LayoutObject>();
            AbePropertyTree tree = CreateTree(target);
            AbeProperty button = Find(tree, "HealButton");

            tree.Defer(() => button.ValueEntry.InvokeMethod());
            Assert.AreEqual(0, target.clicks);

            tree.EndDraw();
            Assert.AreEqual(1, target.clicks);
        }

        [Test]
        public void LabelsAreReadable()
        {
            AbePropertyTree tree = CreateTree(Create<LayoutObject>());

            Assert.AreEqual("Hidden Counter", Find(tree, "hiddenCounter").DefaultLabel.text);
            Assert.AreEqual("Heal Button", Find(tree, "HealButton").DefaultLabel.text);
        }
    }
}
