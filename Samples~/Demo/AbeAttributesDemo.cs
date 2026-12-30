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

    [Required("Pick a target, otherwise nothing is attacked.")]
    public Transform target;

    [ValidateInput(nameof(IsShort), "Use 12 characters or less.")]
    public string title = "Hero";

    // ---------- Lists ----------

    [InfoBox("$DescribeReplies")]
    public List<Reply> replies = new List<Reply> { new Reply(), new Reply() };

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
