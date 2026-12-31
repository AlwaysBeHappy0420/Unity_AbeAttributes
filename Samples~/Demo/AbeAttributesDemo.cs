using System;
using System.Collections.Generic;
using AbeAttributes;
using UnityEngine;

/// <summary>Add this to a GameObject to see what the attributes do.</summary>
public class AbeAttributesDemo : MonoBehaviour
{
    [Serializable]
    public class Reply
    {
        [Dropdown(nameof(Moods))]
        public string mood = "Happy";

        public bool hasReward;

        [ShowIf(nameof(hasReward)), MinValue(1)]
        public int reward = 1;

        private static readonly string[] Moods = { "Happy", "Neutral", "Angry" };

        [Button]
        private void Reset()
        {
            mood = "Neutral";
            hasReward = false;
        }
    }

    [Flags]
    public enum Element
    {
        Fire = 1,
        Water = 2,
        Earth = 4
    }

    public interface IEffect
    {
    }

    [Serializable]
    public class DamageEffect : IEffect
    {
        [MinValue(0)]
        public int amount = 5;
    }

    [Serializable]
    public class HealEffect : IEffect
    {
        public float amount = 3f;
        public float delay = 1f;
    }

    [Serializable]
    public class Drop
    {
        public string name = "Coin";
        public bool isRare;

        [ShowIf(nameof(isRare))]
        public int chance = 10;
    }

    // ---------- Groups ----------

    [GroupStart("Stats")]
    [ProgressBar(nameof(maxHealth), EColor.Red)]
    [OnValueChanged(nameof(OnHealthChanged))]
    public float health = 60f;

    [MinValue(1)]
    public float maxHealth = 100f;

    [GroupEnd]
    [FlexibleRange(1f, nameof(maxHealth))]
    public float healAmount = 20f;

    // Drawn directly after healAmount, which is why it is not at the bottom.
    [Button("Heal", Height = 26f), PropertyOrder(nameof(healAmount))]
    private void Heal()
    {
        health = Mathf.Min(health + healAmount, maxHealth);
    }

    // ---------- Values ----------

    [Header("Values")]
    [Tooltip("Names and values can be different.")]
    [Dropdown(nameof(GetWeapons))]
    public int weapon;

    [EnumFlags]
    public Element resistances = Element.Fire;

    [MinMaxSlider(0f, 10f)]
    public Vector2 damage = new Vector2(2f, 5f);

    [EnumToggleButtons]
    public ButtonMode mode;

    [Tag]
    public string enemyTag = "Untagged";

    [FilePicker("json", RelativeTo = "Assets/StreamingAssets")]
    public string levelFile = "";

    [Required("Pick a target, otherwise nothing is attacked.")]
    public Transform target;

    [ValidateInput(nameof(IsShort), "Use 12 characters or less.")]
    public string title = "Hero";

    // ---------- References ----------

    [Header("References")]
    [Tooltip("Filled automatically when this object has child colliders.")]
    [AutoGet(AutoGetSource.Children)]
    public List<Collider> colliders = new List<Collider>();

    [InfoBox("The button on the right only lists items with the type below.")]
    public AbeDemoItemType itemType;

    [AssetSelector(Field = "type", Value = "$" + nameof(itemType)), InlineEditor]
    public AbeDemoItem item;

    [SerializeReference, SubclassSelector]
    public List<IEffect> effects = new List<IEffect> { new DamageEffect() };

    // ---------- Lists ----------

    [InfoBox("$DescribeReplies")]
    public List<Reply> replies = new List<Reply> { new Reply(), new Reply() };

    [TableList]
    public List<Drop> drops = new List<Drop> { new Drop(), new Drop { name = "Gem", isRare = true } };

    // ---------- Tabs ----------

    [TabGroup("Combat")]
    public int attack = 10;

    public int defense = 5;

    [TabGroup("Look"), GroupEnd]
    public Color color = Color.white;

    // ---------- Foldout and grid ----------

    [FoldoutGroup("Advanced"), GroupEnd]
    [TableMatrix(HorizontalTitle = "X", VerticalTitle = "Y")]
    public SerializableMatrix<bool> shape = new SerializableMatrix<bool>(4, 3);

    // ---------- Not serialized ----------

    [ShowInInspector]
    private readonly Dictionary<string, int> _killsByEnemy = new Dictionary<string, int> { { "Slime", 3 } };

    [ShowInInspector]
    public float HealthPercent => maxHealth > 0f ? health / maxHealth * 100f : 0f;

    [Button(Mode = ButtonMode.PlayMode)]
    private int Attack(int strength, bool critical = false)
    {
        return critical ? strength * 2 : strength;
    }

    private DropdownList<int> GetWeapons()
    {
        DropdownList<int> list = new DropdownList<int>();
        list.Add("Sword", 0);
        list.Add("Bow", 1);
        list.Add("Staff", 2);
        return list;
    }

    private bool IsShort(string value) => value.Length <= 12;

    private string DescribeReplies() => replies.Count + " replies";

    private void OnHealthChanged(float value) => Debug.Log("Health is now " + value, this);
}
