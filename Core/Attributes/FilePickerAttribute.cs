using System;

namespace AbeAttributes
{
    /// <summary>
    /// Adds a button to a string that picks a file. Files can also be dragged onto the field.
    /// The path is stored relative to the project, for example "Assets/Data/levels.json".
    /// </summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class FilePickerAttribute : PathPickerAttribute
    {
        /// <summary>Extension without the dot, for example "json". Null accepts all files.</summary>
        public string Extension { get; }

        public FilePickerAttribute(string extension = null)
        {
            Extension = extension?.TrimStart('.');
        }
    }
}
