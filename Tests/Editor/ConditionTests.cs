using NUnit.Framework;

namespace AbeAttributes.Editor.Tests
{
    public sealed class ConditionTests : AbeTestBase
    {
        [Test]
        public void ShowIfAndHideIfFollowTheMember()
        {
            ConditionObject target = Create<ConditionObject>();
            AbePropertyTree tree = CreateTree(target);

            Assert.IsFalse(UpdateState(Find(tree, "visibleWithFlag")).Visible);
            Assert.IsTrue(UpdateState(Find(tree, "hiddenWithFlag")).Visible);

            target.flag = true;

            Assert.IsTrue(UpdateState(Find(tree, "visibleWithFlag")).Visible);
            Assert.IsFalse(UpdateState(Find(tree, "hiddenWithFlag")).Visible);
        }

        [Test]
        public void ATypoShowsAnErrorInsteadOfHidingTheField()
        {
            AbePropertyState state = UpdateState(Find(CreateTree(Create<ConditionObject>()), "typo"));

            Assert.IsTrue(state.Visible);
            StringAssert.Contains("doesNotExist", Texts(state)[0]);
        }

        [Test]
        public void AnExceptionInAConditionIsReported()
        {
            AbePropertyState state = UpdateState(Find(CreateTree(Create<ConditionObject>()), "throwing"));

            Assert.IsTrue(state.Visible);
            StringAssert.Contains("broken", Texts(state)[0]);
        }

        [Test]
        public void ConditionsCanBeCombinedAndUseOverloadedMethods()
        {
            ConditionObject target = Create<ConditionObject>();
            AbeProperty property = Find(CreateTree(target), "enabledWithBoth");

            Assert.IsFalse(UpdateState(property).Enabled);

            target.flag = true;

            Assert.IsTrue(UpdateState(property).Enabled);
            Assert.IsEmpty(property.State.Messages);
        }

        [Test]
        public void ConditionsInsideOfStructsStayUpToDate()
        {
            ConditionObject target = Create<ConditionObject>();
            AbePropertyTree tree = CreateTree(target);
            AbeProperty number = Find(tree, "structValue", "number");

            Assert.IsFalse(UpdateState(number).Visible);

            target.structValue.showNumber = true;
            RunEvent(tree);

            Assert.IsTrue(UpdateState(number).Visible);
        }
    }
}
