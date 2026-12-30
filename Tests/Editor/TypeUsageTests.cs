using NUnit.Framework;

namespace AbeAttributes.Editor.Tests
{
    public sealed class TypeUsageTests : AbeTestBase
    {
        [Test]
        public void TypesWithoutAttributesUseTheUnityInspector()
        {
            Assert.IsFalse(AbeTypeUsage.NeedsAbe(typeof(PlainObject)));
            Assert.IsFalse(AbeTypeUsage.NeedsAbe(typeof(PlainNode)));
            Assert.IsFalse(AbeTypeUsage.NeedsAbe(typeof(string)));
            Assert.IsFalse(AbeTypeUsage.NeedsAbe(null));
        }

        [Test]
        public void ReferencedObjectsDoNotCount()
        {
            Assert.IsFalse(AbeTypeUsage.NeedsAbe(typeof(ReferencesAbeObject)));
            Assert.IsTrue(AbeTypeUsage.NeedsAbe(typeof(ListObject)));
        }

        [Test]
        public void AttributesInsideOfElementsCount()
        {
            Assert.IsTrue(AbeTypeUsage.NeedsAbe(typeof(Entry)));
            Assert.IsTrue(AbeTypeUsage.NeedsAbe(typeof(System.Collections.Generic.List<Entry>)));
            Assert.IsTrue(AbeTypeUsage.NeedsAbe(typeof(Entry[])));
        }

        [Test]
        public void SerializeReferenceLooksAtSubclasses()
        {
            Assert.IsTrue(AbeTypeUsage.NeedsAbe(typeof(ReferenceObject)));
            Assert.IsFalse(AbeTypeUsage.NeedsAbe(typeof(PlainShape)));
        }
    }
}
