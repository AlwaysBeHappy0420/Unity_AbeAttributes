using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor.Tests
{
    public abstract class AbeTestBase
    {
        private readonly List<Object> _objects = new List<Object>();
        private readonly List<System.IDisposable> _disposables = new List<System.IDisposable>();

        [TearDown]
        public void Cleanup()
        {
            for (int i = _disposables.Count - 1; i >= 0; i--)
                _disposables[i].Dispose();

            foreach (Object item in _objects)
                Object.DestroyImmediate(item);

            _disposables.Clear();
            _objects.Clear();
        }

        protected T Create<T>() where T : ScriptableObject
        {
            T instance = ScriptableObject.CreateInstance<T>();
            _objects.Add(instance);
            return instance;
        }

        protected AbePropertyTree CreateTree(params Object[] targets)
        {
            SerializedObject serializedObject = new SerializedObject(targets);
            AbePropertyTree tree = new AbePropertyTree(serializedObject);

            _disposables.Add(serializedObject);
            _disposables.Add(tree);
            return tree;
        }

        /// <summary>Finds a property by name, also inside of groups and lists.</summary>
        protected static AbeProperty Find(AbePropertyTree tree, params string[] path)
        {
            IReadOnlyList<AbeProperty> level = tree.RootProperties;
            AbeProperty result = null;

            foreach (string name in path)
            {
                result = FindInLevel(level, name);
                Assert.IsNotNull(result, "Property '" + name + "' was not found.");
                level = result.Children;
            }

            return result;
        }

        private static AbeProperty FindInLevel(IReadOnlyList<AbeProperty> level, string name)
        {
            foreach (AbeProperty property in level)
            {
                if (property.IsGroup)
                {
                    AbeProperty inGroup = FindInLevel(property.Children, name);

                    if (inGroup != null)
                        return inGroup;
                }
                else if (property.Name == name)
                {
                    return property;
                }
            }

            return null;
        }

        /// <summary>Does what an Inspector does with a property before it draws it.</summary>
        protected static AbePropertyState UpdateState(AbeProperty property)
        {
            property.Tree.UpdateRuntimeState(property);
            return property.State;
        }

        protected static string[] Texts(AbePropertyState state)
        {
            return state.Messages.Select(message => message.Text).ToArray();
        }

        /// <summary>Runs one GUI event without controls.</summary>
        protected static void RunEvent(AbePropertyTree tree)
        {
            tree.BeginDraw();
            tree.EndDraw();
        }
    }
}
