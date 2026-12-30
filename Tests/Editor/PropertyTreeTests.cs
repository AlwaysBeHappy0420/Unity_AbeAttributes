using System.Linq;
using NUnit.Framework;

namespace AbeAttributes.Editor.Tests
{
    public sealed class PropertyTreeTests : AbeTestBase
    {
        [Test]
        public void ListElementsReceiveTheAttributesOfTheList()
        {
            AbeProperty labels = Find(CreateTree(Create<ListObject>()), "labels");

            Assert.IsTrue(labels.DrawsAbeChildren);
            Assert.AreEqual(2, labels.Children.Count);
            Assert.IsTrue(labels.Children.All(child => child.HasAttribute<DropdownAttribute>()));
            Assert.AreEqual("C", labels.Children[1].GetValue<string>());
        }

        [Test]
        public void ListsWithoutAbeStayWithUnity()
        {
            Assert.IsFalse(Find(CreateTree(Create<ListObject>()), "options").DrawsAbeChildren);
        }

        [Test]
        public void ConditionsInsideOfListElementsUseTheElement()
        {
            ListObject target = Create<ListObject>();
            target.entries.Add(new Entry { showAmount = true });
            target.entries.Add(new Entry { showAmount = false });

            AbeProperty entries = Find(CreateTree(target), "entries");
            Assert.IsTrue(entries.DrawsAbeChildren);

            AbeProperty firstAmount = entries.Children[0].Children.Single(child => child.Name == "amount");
            AbeProperty secondAmount = entries.Children[1].Children.Single(child => child.Name == "amount");

            Assert.IsTrue(UpdateState(firstAmount).Visible);
            Assert.IsFalse(UpdateState(secondAmount).Visible);
        }

        [Test]
        public void ButtonsInsideOfListElementsActOnTheirElement()
        {
            ListObject target = Create<ListObject>();
            target.entries.Add(new Entry { amount = 1 });
            target.entries.Add(new Entry { amount = 2 });

            AbeProperty second = Find(CreateTree(target), "entries").Children[1];
            second.Children.Single(child => child.Name == "Clear").ValueEntry.InvokeMethod();

            Assert.AreEqual(1, target.entries[0].amount);
            Assert.AreEqual(0, target.entries[1].amount);
        }

        [Test]
        public void ChildrenFollowTheSizeOfTheList()
        {
            ListObject target = Create<ListObject>();
            AbePropertyTree tree = CreateTree(target);
            AbeProperty labels = Find(tree, "labels");
            Assert.AreEqual(2, labels.Children.Count);

            target.labels.Add("B");
            RunEvent(tree);
            Assert.AreEqual(3, labels.Children.Count);

            // Nothing changed, so the children must be reused.
            AbeProperty first = labels.Children[0];
            RunEvent(tree);
            Assert.AreSame(first, labels.Children[0]);
        }

        [Test]
        public void SerializeReferenceUsesTheStoredType()
        {
            ReferenceObject target = Create<ReferenceObject>();
            target.shape = new AbeShape { radius = 2f };
            target.shapes.Add(new PlainShape());

            AbePropertyTree tree = CreateTree(target);
            AbeProperty shape = Find(tree, "shape");

            Assert.IsTrue(shape.DrawsAbeChildren);
            Assert.IsTrue(shape.Children.Single().HasAttribute<MinValueAttribute>());

            target.shape = new PlainShape();
            RunEvent(tree);

            Assert.IsFalse(shape.DrawsAbeChildren);
            Assert.AreEqual("size", shape.Children.Single().Name);
        }

        [Test]
        public void OnlyMarkedNonSerializedMembersAreShown()
        {
            AbePropertyTree tree = CreateTree(Create<LayoutObject>());

            Assert.AreEqual(7, Find(tree, "hiddenCounter").GetValue<int>());
            Assert.AreEqual(14, Find(tree, "Doubled").GetValue<int>());
            Assert.IsFalse(tree.RootProperties.Any(property => property.Name == "ignoredCallback"));
            Assert.IsTrue(tree.HasLiveValues);
        }

        [Test]
        public void NumbersKeepTheirPrecision()
        {
            NumberObject target = Create<NumberObject>();
            AbePropertyTree tree = CreateTree(target);

            Assert.AreEqual(5000000000L, Find(tree, "big").GetValue<long>());
            Assert.AreEqual(0.1, Find(tree, "precise").GetValue<double>());
            Assert.AreEqual(200, Find(tree, "small").GetValue<byte>());
            Assert.AreEqual(4000000000, Find(tree, "unsigned").GetValue<uint>());

            Find(tree, "big").SetValue(6000000000L);
            tree.EndDraw();
            Assert.AreEqual(6000000000L, target.big);
        }
    }
}
