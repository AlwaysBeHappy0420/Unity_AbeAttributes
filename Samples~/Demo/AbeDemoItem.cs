using AbeAttributes;
using UnityEngine;

public enum AbeDemoItemType
{
    Weapon,
    Potion
}

/// <summary>Create some with Assets > Create > Abe Demo Item to try AssetSelector.</summary>
[CreateAssetMenu(menuName = "Abe Demo Item")]
public class AbeDemoItem : ScriptableObject
{
    [EnumToggleButtons]
    public AbeDemoItemType type;

    [MinValue(0)]
    public int price = 10;
}
