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
            float[] heights = { 20f, 60f, 20f };

            // Dragging the first row down.
            Assert.AreEqual(0, AbeListView.GetDropRow(heights, 0, 0f));
            Assert.AreEqual(0, AbeListView.GetDropRow(heights, 0, 30f));
            Assert.AreEqual(1, AbeListView.GetDropRow(heights, 0, 31f));
            Assert.AreEqual(1, AbeListView.GetDropRow(heights, 0, 70f));
            Assert.AreEqual(2, AbeListView.GetDropRow(heights, 0, 71f));

            // Dragging the last row up.
            Assert.AreEqual(2, AbeListView.GetDropRow(heights, 2, 80f));
            Assert.AreEqual(1, AbeListView.GetDropRow(heights, 2, 50f));
            Assert.AreEqual(0, AbeListView.GetDropRow(heights, 2, 10f));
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
