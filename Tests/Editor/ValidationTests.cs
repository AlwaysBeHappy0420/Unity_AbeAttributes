using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AbeAttributes.Editor.Tests
{
    public sealed class ValidationTests : AbeTestBase
    {
        [Test]
        public void ValuesAreLimited()
        {
            ValidationObject target = Create<ValidationObject>();
            target.limited = 50;
            target.limitedVector = new Vector2(1f, 9f);

            AbePropertyTree tree = CreateTree(target);
            UpdateState(Find(tree, "limited"));
            UpdateState(Find(tree, "limitedVector"));
            tree.EndDraw();

            Assert.AreEqual(10, target.limited);
            Assert.AreEqual(new Vector2(1f, 3f), target.limitedVector);
        }

        [Test]
        public void ValuesInsideOfTheLimitAreNotWritten()
        {
            AbePropertyTree tree = CreateTree(Create<ValidationObject>());

            UpdateState(Find(tree, "limited"));
            UpdateState(Find(tree, "limitedVector"));

            Assert.IsFalse(tree.SerializedObject.hasModifiedProperties);
        }

        [Test]
        public void LargeIntegersAreNotRounded()
        {
            Assert.AreEqual(16777217, AbeNumericLimitUtility.Limit(16777217, 16777216f, true));
            Assert.AreEqual(int.MaxValue, AbeNumericLimitUtility.Limit(int.MaxValue, 0f, true));
            Assert.AreEqual(3, AbeNumericLimitUtility.Limit(1, 2.5f, true));
            Assert.AreEqual(2, AbeNumericLimitUtility.Limit(9, 2.5f, false));
        }

        [Test]
        public void LimitsOnAListApplyToItsElements()
        {
            ValidationObject target = Create<ValidationObject>();
            target.limitedList[0] = -4;

            AbePropertyTree tree = CreateTree(target);
            AbeProperty list = Find(tree, "limitedList");

            Assert.IsEmpty(UpdateState(list).Messages);
            UpdateState(list.Children[0]);
            tree.EndDraw();

            Assert.AreEqual(1, target.limitedList[0]);
        }

        [Test]
        public void MessagesOfABrokenObject()
        {
            string[] issues = AbeValidation
                .Validate(Create<ValidationObject>())
                .Select(issue => issue.PropertyPath + ": " + issue.Message.Text)
                .ToArray();

            Assert.AreEqual(7, issues.Length, string.Join("\n", issues));
            StringAssert.StartsWith("wrongType: MinValue can be used only on", issues[0]);
            Assert.AreEqual("reference: reference is required", issues[1]);
            Assert.AreEqual("title: Name me", issues[2]);
            Assert.AreEqual("wholeList: wholeList is invalid.", issues[3]);
            StringAssert.StartsWith("eachElement.Array.data[1]:", issues[4]);
            Assert.AreEqual("even: must be even", issues[5]);
            StringAssert.Contains("missingCallback", issues[6]);
        }

        [Test]
        public void PlainObjectsHaveNoIssues()
        {
            Assert.IsEmpty(AbeValidation.Validate(Create<PlainObject>()));
        }
    }
}
