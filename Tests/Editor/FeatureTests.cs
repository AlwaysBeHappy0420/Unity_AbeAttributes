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

        [Test]
        public void ReferencesInACircleDoNotHang()
        {
            CyclicObject target = Create<CyclicObject>();
            target.root = new CyclicNode { next = new CyclicNode() };
            target.root.next.next = target.root;

            // Each node is visited once.
            CollectionAssert.AreEqual(
                new[] { "root.title", "root.next.title" },
                AbeValidation.Validate(target).Select(issue => issue.PropertyPath));

            Assert.AreEqual(0, AbeAutoGet.FillAll(target, false));
        }

        [Test]
        public void ConditionsMustBeTrueForAllSelectedObjects()
        {
            ConditionObject first = Create<ConditionObject>();
            ConditionObject second = Create<ConditionObject>();
            first.flag = true;

            AbePropertyTree tree = CreateTree(first, second);
            Assert.IsFalse(UpdateState(Find(tree, "visibleWithFlag")).Visible);
            Assert.IsFalse(UpdateState(Find(tree, "hiddenWithFlag")).Visible);
            Assert.IsFalse(UpdateState(Find(tree, "enabledWithBoth")).Enabled);

            second.flag = true;
            RunEvent(tree);
            Assert.IsTrue(UpdateState(Find(tree, "visibleWithFlag")).Visible);
            Assert.IsTrue(UpdateState(Find(tree, "enabledWithBoth")).Enabled);
        }

        [Test]
        public void EveryFoldoutInsideOfAnElementMovesAlong()
        {
            NestedObject target = Create<NestedObject>();

            using (SerializedObject serializedObject = new SerializedObject(target))
            {
                SerializedProperty items = serializedObject.FindProperty("items");
                items.GetArrayElementAtIndex(0).isExpanded = true;
                items.GetArrayElementAtIndex(0).FindPropertyRelative("inner").isExpanded = true;
                items.GetArrayElementAtIndex(2).FindPropertyRelative("inner").isExpanded = false;

                AbeCollectionDrawer.MoveElement(items, 0, 2);

                Assert.IsTrue(items.GetArrayElementAtIndex(2).isExpanded);
                Assert.IsTrue(items.GetArrayElementAtIndex(2).FindPropertyRelative("inner").isExpanded);
                Assert.IsFalse(items.GetArrayElementAtIndex(0).isExpanded);
                Assert.IsFalse(items.GetArrayElementAtIndex(0).FindPropertyRelative("inner").isExpanded);
            }
        }

        [Test]
        public void EnumButtonsKeepTheOrderAndNamesOfTheCode()
        {
            AbeEnumOptions options = new AbeEnumOptions(typeof(Direction));

            CollectionAssert.AreEqual(
                new[] { "Down", "Up", "To the left" },
                Enumerable.Range(0, options.Count).Select(index => options.GetLabel(index).text));

            Assert.IsTrue(options.IsOn(Direction.Up, 1));
            Assert.IsFalse(options.IsOn(Direction.Up, 0));
            Assert.AreEqual(Direction.Left, options.Toggle(Direction.Up, 2));
        }

        [Test]
        public void FlagButtonsToggleEachValue()
        {
            AbeEnumOptions options = new AbeEnumOptions(typeof(Abilities));

            Assert.AreEqual(Abilities.Walk | Abilities.Fly, options.Toggle(Abilities.Walk, 3));
            Assert.AreEqual(Abilities.Fly, options.Toggle(Abilities.Walk | Abilities.Fly, 1));
            Assert.AreEqual(Abilities.None, options.Toggle(Abilities.All, 0));
            Assert.AreEqual(Abilities.All, options.Toggle(Abilities.Swim, 4));
            Assert.AreEqual(Abilities.None, options.Toggle(Abilities.All, 4));

            Assert.IsTrue(options.IsOn(Abilities.None, 0));
            Assert.IsFalse(options.IsOn(Abilities.Walk, 0));
            Assert.IsFalse(options.IsOn(Abilities.Walk, 4));
        }

        [Test]
        public void PathsAreStoredRelativeToTheProjectOrFolder()
        {
            const string project = "C:/Game";

            Assert.IsTrue(AbePathUtility.TryGetStoredPath("C:\\Game\\Assets\\a.json", null, project, out string stored));
            Assert.AreEqual("Assets/a.json", stored);

            Assert.IsTrue(AbePathUtility.TryGetStoredPath("D:/Other/a.json", null, project, out stored));
            Assert.AreEqual("D:/Other/a.json", stored);

            Assert.IsTrue(AbePathUtility.TryGetStoredPath("C:/Game/Assets/StreamingAssets/x/a.json", "Assets/StreamingAssets/", project, out stored));
            Assert.AreEqual("x/a.json", stored);
            Assert.AreEqual("Assets/StreamingAssets/x/a.json", AbePathUtility.ToDiskPath(stored, "Assets/StreamingAssets/"));

            Assert.IsFalse(AbePathUtility.TryGetStoredPath("C:/Game/Assets/a.json", "Assets/StreamingAssets", project, out _));
        }

        [Test]
        public void MissingFilesAndWrongUseAreReported()
        {
            AbePropertyTree tree = CreateTree(Create<PathObject>());

            StringAssert.Contains("does not exist", Texts(UpdateState(Find(tree, "missingFile")))[0]);
            Assert.IsEmpty(UpdateState(Find(tree, "folder")).Messages);
            StringAssert.Contains("works only on components", AbeAutoGet.GetUsageError(Find(tree, "notOnAnAsset")));
        }
    }
}
