#pragma warning disable CS0649 // Unity and reflection assign these fields.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AbeAttributes.Editor.Tests
{
    internal class PlainObject : ScriptableObject
    {
        public int number;
        public List<string> names = new List<string>();
        public PlainNode node = new PlainNode();
        public Action callback;
    }

    [Serializable]
    internal class PlainNode
    {
        public int value;
        public Vector3 position;
    }

    internal class ReferencesAbeObject : ScriptableObject
    {
        // Only a reference. What is inside the other object must not matter.
        public ListObject other;
    }

    internal class ListObject : ScriptableObject
    {
        public List<string> options = new List<string> { "A", "B", "C" };

        [Dropdown(nameof(options))]
        public List<string> labels = new List<string> { "A", "C" };

        public List<Entry> entries = new List<Entry>();
    }

    [Serializable]
    internal class Entry
    {
        public bool showAmount;

        [ShowIf(nameof(showAmount))]
        public int amount;

        [Button]
        private void Clear() => amount = 0;
    }

    [Serializable]
    internal struct StructValue
    {
        public bool showNumber;

        [ShowIf(nameof(showNumber))]
        public int number;
    }

    internal class ConditionObject : ScriptableObject
    {
        public bool flag;

        [ShowIf(nameof(flag))]
        public int visibleWithFlag;

        [HideIf(nameof(flag))]
        public int hiddenWithFlag;

        [ShowIf("doesNotExist")]
        public int typo;

        [EnableIf(EConditionOperator.And, nameof(flag), nameof(IsReady))]
        public int enabledWithBoth;

        [ShowIf(nameof(Throws))]
        public int throwing;

        public StructValue structValue;

        private bool IsReady() => true;

        // An overload used to make the lookup ambiguous.
        private bool IsReady(int unused) => false;

        private bool Throws() => throw new InvalidOperationException("broken");
    }

    internal class ValidationObject : ScriptableObject
    {
        [MinValue(0), MaxValue(10)]
        public int limited = 5;

        [MaxValue(nameof(dynamicMaximum))]
        public Vector2 limitedVector;

        public float dynamicMaximum = 3f;

        [MinValue(1)]
        public List<int> limitedList = new List<int> { 5 };

        [MinValue(0)]
        public string wrongType = "text";

        [Required]
        public ScriptableObject reference;

        [Required("Name me")]
        public string title = "";

        [ValidateInput(nameof(IsShort))]
        public List<int> wholeList = new List<int> { 1, 2, 3 };

        [ValidateInput(nameof(IsPositive))]
        public List<int> eachElement = new List<int> { 1, -1 };

        [EvenNumber]
        public int even = 3;

        [OnValueChanged("missingCallback")]
        public int brokenCallback;

        private bool IsShort(List<int> values) => values.Count < 3;

        private bool IsPositive(int value) => value > 0;
    }

    // Stands for a validator that a user writes in another assembly.
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class EvenNumberAttribute : AbeAttribute
    {
    }

    internal sealed class EvenNumberValidator : AbeValidator<EvenNumberAttribute>
    {
        protected override void Validate(AbeProperty property, EvenNumberAttribute attribute)
        {
            if (property.GetValue<int>() % 2 != 0)
                property.State.AddError("must be even");
        }
    }

    internal class LayoutObject : ScriptableObject
    {
        [GroupStart("Stats", GroupStyle.Horizontal)]
        public int health;

        [GroupEnd]
        public int mana;

        [FoldoutGroup("Advanced", true), GroupEnd]
        public int secret;

        [CustomGroup("Mine"), GroupEnd]
        public int custom;

        [PropertyOrder(-1)]
        public int first;

        [ShowInInspector]
        private int hiddenCounter = 7;

        public Action ignoredCallback;

        [ShowInInspector]
        public int Doubled => hiddenCounter * 2;

        public int clicks;

        [Button("Heal"), PropertyOrder(nameof(health))]
        private void HealButton() => clicks++;

        [Button, PropertyOrder(nameof(health))]
        private void Damage() => clicks--;
    }

    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class CustomGroupAttribute : AbeGroupAttribute
    {
        public CustomGroupAttribute(string name)
        {
            Name = name;
        }
    }

    internal class CallbackObject : ScriptableObject
    {
        [OnValueChanged(nameof(OnHealthChanged)), MaxValue(100)]
        public int health;

        [OnValueChanged(nameof(OnListChanged))]
        public List<Entry> entries = new List<Entry>();

        [NonSerialized]
        public List<int> received = new List<int>();

        [NonSerialized]
        public int listChanges;

        private void OnHealthChanged(int value) => received.Add(value);

        private void OnListChanged() => listChanges++;
    }

    internal class NumberObject : ScriptableObject
    {
        [PropertySpace] public long big = 5000000000L;
        [PropertySpace] public double precise = 0.1;
        [PropertySpace] public byte small = 200;
        [PropertySpace] public uint unsigned = 4000000000;
    }

    internal class ReferenceObject : ScriptableObject
    {
        [SerializeReference] public IShape shape;
        [SerializeReference] public List<IShape> shapes = new List<IShape>();
    }

    internal interface IShape
    {
    }

    [Serializable]
    internal class PlainShape : IShape
    {
        public float size;
    }

    [Serializable]
    internal class AbeShape : IShape
    {
        [MinValue(0)]
        public float radius;
    }

    internal class TabObject : ScriptableObject
    {
        public int before;

        [TabGroup("Combat")]
        public int attack;

        public int defense;

        [TabGroup("Look")]
        public int color;

        [GroupStart("Inside"), GroupEnd]
        public int material;

        [TabGroup("Hidden", ShowIf = nameof(showHidden)), GroupEnd]
        public int secret;

        public bool showHidden;

        [TabGroup("Second bar"), GroupEnd]
        public int second;
    }

    internal interface IEffect
    {
    }

    [Serializable]
    internal class DamageEffect : IEffect
    {
        [MinValue(0)]
        public int amount = 5;
    }

    [Serializable]
    internal class HealEffect : IEffect
    {
        public int amount = 1;
    }

    [Serializable]
    internal abstract class AbstractEffect : IEffect
    {
    }

    internal class NotSerializableEffect : IEffect
    {
    }

    [Serializable]
    internal class NoDefaultConstructorEffect : IEffect
    {
        public NoDefaultConstructorEffect(int value)
        {
        }
    }

    internal class EffectObject : ScriptableObject
    {
        [SerializeReference, SubclassSelector, OnValueChanged(nameof(OnChanged))]
        public IEffect effect;

        [SerializeReference, SubclassSelector]
        public List<IEffect> effects = new List<IEffect>();

        [NonSerialized]
        public int changes;

        private void OnChanged() => changes++;
    }

    internal enum ItemKind
    {
        Weapon,
        Potion
    }

    internal class ItemAsset : ScriptableObject
    {
        public ItemKind kind;
        public bool isRare;
        public string label = "";
    }

    internal class AssetObject : ScriptableObject
    {
        public ItemKind wantedKind = ItemKind.Potion;

        [AssetSelector(Field = "kind", Value = ItemKind.Weapon)]
        public ItemAsset weapon;

        [AssetSelector(Field = "kind", Value = "$" + nameof(wantedKind))]
        public ItemAsset wanted;

        [AssetSelector("Big", Folder = "Assets/Items")]
        public ItemAsset big;

        [AssetsOnly]
        public ItemAsset assetOnly;

        [SceneObjectsOnly]
        public ItemAsset sceneOnly;

        [TableList]
        public List<PlainNode> table = new List<PlainNode> { new PlainNode() };
    }

    [Serializable]
    internal class CyclicNode
    {
        [Required]
        public string title = "";

        [SerializeReference]
        public CyclicNode next;
    }

    internal class CyclicObject : ScriptableObject
    {
        [SerializeReference]
        public CyclicNode root;
    }

    internal enum Direction
    {
        Down = 1,
        Up = 0,

        [InspectorName("To the left")]
        Left = 5
    }

    [Flags]
    internal enum Abilities
    {
        None = 0,
        Walk = 1,
        Swim = 2,
        Fly = 4,
        All = 7
    }

    internal class PathObject : ScriptableObject
    {
        [FilePicker("json")]
        public string missingFile = "Assets/does-not-exist.json";

        [FolderPicker]
        public string folder = "";

        [AutoGet]
        public Transform notOnAnAsset;
    }

    [Serializable]
    internal class Outer
    {
        public Entry inner = new Entry();
    }

    internal class NestedObject : ScriptableObject
    {
        [Required]
        public List<Outer> items = new List<Outer> { new Outer(), new Outer(), new Outer() };
    }
}
