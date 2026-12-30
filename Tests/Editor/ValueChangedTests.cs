using NUnit.Framework;

namespace AbeAttributes.Editor.Tests
{
    public sealed class ValueChangedTests : AbeTestBase
    {
        [Test]
        public void CallbackReceivesTheNewValueOnce()
        {
            CallbackObject target = Create<CallbackObject>();
            AbePropertyTree tree = CreateTree(target);

            tree.BeginDraw();
            Find(tree, "health").SetValue(30);
            Assert.IsEmpty(target.received);
            tree.EndDraw();

            CollectionAssert.AreEqual(new[] { 30 }, target.received);

            RunEvent(tree);
            Assert.AreEqual(1, target.received.Count);
        }

        [Test]
        public void SettingTheSameValueIsNotAChange()
        {
            CallbackObject target = Create<CallbackObject>();
            AbePropertyTree tree = CreateTree(target);

            tree.BeginDraw();
            Find(tree, "health").SetValue(0);
            tree.EndDraw();

            Assert.IsEmpty(target.received);
        }

        [Test]
        public void AListIsNotifiedAboutChangesInside()
        {
            CallbackObject target = Create<CallbackObject>();
            target.entries.Add(new Entry());
            AbePropertyTree tree = CreateTree(target);

            tree.BeginDraw();
            Find(tree, "entries").Children[0].Children[1].SetValue(5);
            tree.EndDraw();

            Assert.AreEqual(5, target.entries[0].amount);
            Assert.AreEqual(1, target.listChanges);
        }

        [Test]
        public void EverySelectedObjectIsNotified()
        {
            CallbackObject first = Create<CallbackObject>();
            CallbackObject second = Create<CallbackObject>();
            AbePropertyTree tree = CreateTree(first, second);

            tree.BeginDraw();
            Find(tree, "health").SetValue(4);
            tree.EndDraw();

            CollectionAssert.AreEqual(new[] { 4 }, first.received);
            CollectionAssert.AreEqual(new[] { 4 }, second.received);
        }
    }
}
