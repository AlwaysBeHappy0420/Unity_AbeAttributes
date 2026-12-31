using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// A popup list with a search box. A "/" in a label creates a sub menu.
    /// The callback runs in the popup window, so change values inside of
    /// <see cref="AbePropertyTree.ApplyChange"/>.
    /// </summary>
    public sealed class AbeSearchDropdown : AdvancedDropdown
    {
        private readonly string _title;
        private readonly IReadOnlyList<string> _labels;
        private readonly Action<int> _onSelected;

        private AbeSearchDropdown(string title, IReadOnlyList<string> labels, Action<int> onSelected, float width)
            : base(new AdvancedDropdownState())
        {
            _title = title;
            _labels = labels;
            _onSelected = onSelected;
            minimumSize = new Vector2(Mathf.Max(width, 220f), 280f);
        }

        /// <param name="onSelected">Receives the index of the label that was clicked.</param>
        public static void Show(Rect rect, string title, IReadOnlyList<string> labels, Action<int> onSelected)
        {
            new AbeSearchDropdown(title, labels, onSelected, rect.width).Show(rect);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            AdvancedDropdownItem root = new AdvancedDropdownItem(_title);
            Dictionary<string, AdvancedDropdownItem> menus = new Dictionary<string, AdvancedDropdownItem>();

            for (int i = 0; i < _labels.Count; i++)
            {
                string label = _labels[i];
                int split = label.LastIndexOf('/');

                AdvancedDropdownItem parent = split > 0
                    ? GetMenu(root, menus, label.Substring(0, split))
                    : root;

                parent.AddChild(new Item(label.Substring(split + 1), i));
            }

            return root;
        }

        private static AdvancedDropdownItem GetMenu(
            AdvancedDropdownItem root,
            Dictionary<string, AdvancedDropdownItem> menus,
            string path)
        {
            if (menus.TryGetValue(path, out AdvancedDropdownItem menu))
                return menu;

            int split = path.LastIndexOf('/');

            AdvancedDropdownItem parent = split > 0
                ? GetMenu(root, menus, path.Substring(0, split))
                : root;

            menu = new AdvancedDropdownItem(path.Substring(split + 1));
            parent.AddChild(menu);
            menus.Add(path, menu);
            return menu;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is Item selected)
                _onSelected(selected.Index);
        }

        private sealed class Item : AdvancedDropdownItem
        {
            public int Index { get; }

            public Item(string name, int index) : base(name)
            {
                Index = index;
            }
        }
    }
}
