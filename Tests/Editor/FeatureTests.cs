using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace AbeAttributes.Editor.Tests
{
    public sealed class FeatureTests : AbeTestBase
    {
        [Test]
        public void TabsThatFollowEachOtherShareOneBar()
        {
            AbePropertyTree tree = CreateTree(Create<TabObject>());

            CollectionAssert.AreEqual(
                new[] { "Script", "before", "Tabs", "showHidden", "Tabs" },
                tree.RootProperties.Select(property => property.Name));

            AbeProperty bar = tree.RootProperties[2];

            CollectionAssert.AreEqual(
                new[] { "Combat", "Look", "Hidden" },
                bar.Children.Select(tab => tab.Name));

            CollectionAssert.AreEqual(
                new[] { "attack", "defense" },
                bar.Children[0].Children.Select(child => child.Name));

            CollectionAssert.AreEqual(
                new[] { "color", "Inside" },
                bar.Children[1].Children.Select(child => child.Name));

            CollectionAssert.AreEqual(
                new[] { "Second bar" },
                tree.RootProperties[4].Children.Select(tab => tab.Name));
        }

        [Test]
        public void SubclassSelectorOnlyOffersClassesThatUnityCanStore()
        {
            CollectionAssert.AreEqual(
                new[] { typeof(DamageEffect), typeof(HealEffect) },
                AbeSubclassUtility.GetTypes(typeof(IEffect)));

            Assert.IsEmpty(AbeSubclassUtility.GetTypes(typeof(object)));
        }

        [Test]
        public void EverySelectedObjectGetsItsOwnInstance()
        {
            EffectObject first = Create<EffectObject>();
            EffectObject second = Create<EffectObject>();
            AbePropertyTree tree = CreateTree(first, second);

            tree.ApplyChange(() => SubclassSelectorDrawer.SetType(Find(tree, "effect"), typeof(DamageEffect)));

            Assert.IsInstanceOf<DamageEffect>(first.effect);
            Assert.IsInstanceOf<DamageEffect>(second.effect);
            Assert.AreNotSame(first.effect, second.effect);
            Assert.AreEqual(1, first.changes);

            tree.ApplyChange(() => SubclassSelectorDrawer.SetType(Find(tree, "effect"), null));
            Assert.IsNull(first.effect);
        }

        [Test]
        public void NewReferenceElementsStartEmpty()
        {
            EffectObject target = Create<EffectObject>();
            target.effects.Add(new HealEffect());

            using (SerializedObject serializedObject = new SerializedObject(target))
            {
                AbeCollectionDrawer.ResizeSerialized(serializedObject.FindProperty("effects"), 2);
                serializedObject.ApplyModifiedProperties();
            }

            Assert.AreEqual(2, target.effects.Count);
            Assert.IsInstanceOf<HealEffect>(target.effects[0]);
            Assert.IsNull(target.effects[1]);
        }

        [Test]
        public void AssetsAreFilteredByAField()
        {
            ItemAsset item = Create<ItemAsset>();
            item.kind = ItemKind.Potion;
            item.isRare = true;

            bool found = false;
            Assert.IsTrue(AbeAssetFinder.MatchesField(item, "kind", ItemKind.Potion, ref found));
            Assert.IsFalse(AbeAssetFinder.MatchesField(item, "kind", ItemKind.Weapon, ref found));
            Assert.IsTrue(AbeAssetFinder.MatchesField(item, "isRare", null, ref found));
            Assert.IsTrue(found);

            found = false;
            Assert.IsFalse(AbeAssetFinder.MatchesField(item, "typo", null, ref found));
            Assert.IsFalse(found);
        }

        [Test]
        public void ObjectsFromTheWrongPlaceAreReported()
        {
            AssetObject target = Create<AssetObject>();
            target.assetOnly = Create<ItemAsset>();
            target.sceneOnly = Create<ItemAsset>();

            AbePropertyTree tree = CreateTree(target);

            StringAssert.Contains("must be an asset", Texts(UpdateState(Find(tree, "assetOnly")))[0]);
            Assert.IsEmpty(UpdateState(Find(tree, "sceneOnly")).Messages);
        }

        [Test]
        public void ATableDrawsPlainClasses()
        {
            Assert.IsTrue(Find(CreateTree(Create<AssetObject>()), "table").DrawsAbeChildren);
        }

        [Test]
        public void ChangesAfterClosingTheInspectorAreIgnored()
        {
            AbePropertyTree tree = CreateTree(Create<EffectObject>());
            bool ran = false;

            tree.Dispose();
            tree.ApplyChange(() => ran = true);

            Assert.IsFalse(ran);
        }
    }
}
