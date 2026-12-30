using System;

namespace AbeAttributes
{
    /// <summary>
    /// Draws a grid of toggles. Works on SerializableMatrix&lt;bool&gt;, which Unity saves,
    /// and on bool[,], which Unity does not save.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public class TableMatrixAttribute : DrawerAttribute
    {
        public string HorizontalTitle { get; set; }
        public string VerticalTitle { get; set; }

        public string DrawElementMethod { get; set; }

        public TableMatrixAttribute()
        {
        }
    }
}