using System;

namespace AbeAttributes
{
    /// <summary>Same as <see cref="FilePickerAttribute"/>, for folders.</summary>
    [AttributeUsage(
        AttributeTargets.Field | AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class FolderPickerAttribute : PathPickerAttribute
    {
    }
}
