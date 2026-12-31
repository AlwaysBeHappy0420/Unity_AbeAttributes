namespace AbeAttributes
{
    /// <summary>Shared options of <see cref="FilePickerAttribute"/> and <see cref="FolderPickerAttribute"/>.</summary>
    public abstract class PathPickerAttribute : DrawerAttribute
    {
        public override bool ApplyToCollectionElement => true;

        /// <summary>
        /// Stores the path relative to this folder. Paths that start with "Assets/" do not
        /// exist in a build, so use "Assets/StreamingAssets" for files that are read at
        /// runtime.
        /// </summary>
        public string RelativeTo { get; set; }
    }
}
