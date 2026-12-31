using System;

namespace AbeAttributes
{
    /// <summary>
    /// Adds a searchable list of matching assets to an object field. All conditions are
    /// optional and are combined.
    /// <code>
    /// [AssetSelector("Enemy")]                                      // name contains "Enemy"
    /// [AssetSelector(Folder = "Assets/Items")]                      // only from this folder
    /// [AssetSelector(Field = "type", Value = ItemType.Weapon)]      // asset.type == Weapon
    /// [AssetSelector(Field = "type", Value = "$currentType")]       // compare with own member
    /// </code>
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class AssetSelectorAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;

        /// <summary>
        /// Search text, with the same syntax as the Project window. For example
        /// "Enemy", or "l:Boss" for assets with the label Boss.
        /// </summary>
        public string Search { get; }

        /// <summary>Folder to search in, for example "Assets/Prefabs". The default is "Assets".</summary>
        public string Folder { get; set; }

        /// <summary>
        /// Name of a field, property or parameterless method of the asset. For prefabs, every
        /// component on the root is checked.
        /// </summary>
        public string Field { get; set; }

        /// <summary>
        /// What <see cref="Field"/> must be equal to. Without a value, the field must be true
        /// or not empty. Start with "$" to read the value from a member of this object.
        /// </summary>
        public object Value { get; set; }

        public AssetSelectorAttribute(string search = null)
        {
            Search = search;
        }
    }
}
