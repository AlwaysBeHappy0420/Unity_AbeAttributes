using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor.Tests
{
    public sealed class UtilityTests : AbeTestBase
    {
        [Test]
        public void DropdownListKeepsNamesAndValuesApart()
        {
            DropdownList<int> list = new DropdownList<int>();
            list.Add("Sword", 10);
            list.Add("Bow", 20);

            AbeDropdownOptions options = AbeDropdownOptions.Create(list);

            CollectionAssert.AreEqual(new[] { "Sword", "Bow" }, options.Labels.Select(label => label.text));
            CollectionAssert.AreEqual(new object[] { 10, 20 }, options.Values);
            Assert.AreEqual(1, options.IndexOf(20));
            Assert.AreEqual(1, options.IndexOf(20f));
            Assert.AreEqual(-1, options.IndexOf(30));
        }

        [Test]
        public void DropdownRejectsOtherValues()
        {
            Assert.IsNull(AbeDropdownOptions.Create(null));
            Assert.IsNull(AbeDropdownOptions.Create("text"));
            Assert.IsNull(AbeDropdownOptions.Create(5));
        }

        [Test]
        public void DraggedElementsLandWhereTheyAreDropped()
        {
            List<Rect> rows = new List<Rect>
            {
                new Rect(0, 0, 100, 20),
                new Rect(0, 20, 100, 60),
                new Rect(0, 80, 100, 20)
            };

            Assert.AreEqual(0, AbeCollectionDrawer.GetInsertIndex(rows, -5f));
            Assert.AreEqual(1, AbeCollectionDrawer.GetInsertIndex(rows, 15f));
            Assert.AreEqual(1, AbeCollectionDrawer.GetInsertIndex(rows, 45f));
            Assert.AreEqual(2, AbeCollectionDrawer.GetInsertIndex(rows, 55f));
            Assert.AreEqual(3, AbeCollectionDrawer.GetInsertIndex(rows, 500f));

            Assert.AreEqual(2, AbeCollectionDrawer.GetTargetIndex(0, 3));
            Assert.AreEqual(0, AbeCollectionDrawer.GetTargetIndex(0, 1));
            Assert.AreEqual(0, AbeCollectionDrawer.GetTargetIndex(2, 0));
        }

        [Test]
        public void MovedElementsKeepTheirFoldoutState()
        {
            ListObject target = Create<ListObject>();

            using (SerializedObject serializedObject = new SerializedObject(target))
            {
                SerializedProperty options = serializedObject.FindProperty("options");

                options.GetArrayElementAtIndex(0).isExpanded = true;

                AbeCollectionDrawer.MoveElement(options, 0, 2);
                serializedObject.ApplyModifiedProperties();
                CollectionAssert.AreEqual(new[] { "B", "C", "A" }, target.options);
                Assert.IsTrue(options.GetArrayElementAtIndex(2).isExpanded);
                Assert.IsFalse(options.GetArrayElementAtIndex(0).isExpanded);
            }
        }

        [Test]
        public void MatrixKeepsCellsWhenItGrows()
        {
            SerializableMatrix<bool> matrix = new SerializableMatrix<bool>(2, 2);
            matrix[1, 1] = true;
            matrix.Resize(4, 3);

            Assert.AreEqual(4, matrix.Width);
            Assert.AreEqual(3, matrix.Height);
            Assert.IsTrue(matrix[1, 1]);
            Assert.IsFalse(matrix[1, 0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => matrix[4, 0] = true);
        }
    }
}
