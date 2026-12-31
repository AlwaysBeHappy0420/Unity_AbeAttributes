using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class EnumToggleButtonsDrawer : AbeAttributeDrawer<EnumToggleButtonsAttribute>
    {
        private const float ButtonPadding = 6f;

        private AbeEnumOptions _options;

        // The Layout event decides the number of rows but does not know the width yet.
        private float _width;

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            EnumToggleButtonsAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            if (!property.ValueType.IsEnum || !(property.GetValue() is Enum value))
            {
                EditorGUILayout.HelpBox("EnumToggleButtons can be used only on enums.", MessageType.Warning);
                CallNextDrawer(property, label);
                return;
            }

            _options ??= new AbeEnumOptions(property.ValueType);

            using (var scope = new AbePropertyScope(property, label))
            using (new EditorGUI.DisabledScope(!property.CanWrite))
            {
                int columns = GetColumns();
                int rows = Mathf.Max(1, (_options.Count + columns - 1) / columns);
                float lineHeight = EditorGUIUtility.singleLineHeight;

                Rect rect = EditorGUILayout.GetControlRect(true, rows * lineHeight);
                Rect buttons = EditorGUI.PrefixLabel(rect, scope.Label);

                if (Event.current.type == EventType.Repaint && !Mathf.Approximately(_width, buttons.width))
                {
                    _width = buttons.width;

                    if (EditorWindow.focusedWindow != null)
                        EditorWindow.focusedWindow.Repaint();
                }

                for (int i = 0; i < _options.Count; i++)
                {
                    Rect button = new Rect(
                        buttons.x + buttons.width / columns * (i % columns),
                        buttons.y + lineHeight * (i / columns),
                        buttons.width / columns,
                        lineHeight);

                    bool isOn = !EditorGUI.showMixedValue && _options.IsOn(value, i);

                    if (GUI.Toggle(button, isOn, _options.GetLabel(i), GetStyle(i, columns)) != isOn)
                        property.SetValue(_options.Toggle(value, i));
                }
            }
        }

        // Buttons of one row are joined, like those of a toolbar.
        private GUIStyle GetStyle(int index, int columns)
        {
            bool isFirst = index % columns == 0;
            bool isLast = index % columns == columns - 1 || index == _options.Count - 1;

            if (isFirst && isLast)
                return EditorStyles.miniButton;

            return isFirst
                ? EditorStyles.miniButtonLeft
                : isLast ? EditorStyles.miniButtonRight : EditorStyles.miniButtonMid;
        }

        private int GetColumns()
        {
            if (_width <= 0f || _options.Count == 0)
                return Mathf.Max(1, _options.Count);

            float widest = 0f;

            for (int i = 0; i < _options.Count; i++)
                widest = Mathf.Max(widest, EditorStyles.miniButton.CalcSize(_options.GetLabel(i)).x);

            return Mathf.Clamp(Mathf.FloorToInt(_width / (widest + ButtonPadding)), 1, _options.Count);
        }
    }

    /// <summary>The values of an enum type and how clicking on one changes the current value.</summary>
    internal sealed class AbeEnumOptions
    {
        private readonly Type _type;
        private readonly bool _isFlags;
        private readonly List<long> _values = new List<long>();
        private readonly List<GUIContent> _labels = new List<GUIContent>();

        public int Count => _values.Count;

        public AbeEnumOptions(Type type)
        {
            _type = type;
            _isFlags = type.IsDefined(typeof(FlagsAttribute), false);

            // Fields keep the order of the source code, Enum.GetValues sorts them.
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.IsDefined(typeof(ObsoleteAttribute), false))
                    continue;

                InspectorNameAttribute name = field.GetCustomAttribute<InspectorNameAttribute>();

                _values.Add(ToLong(field.GetValue(null)));
                _labels.Add(new GUIContent(name?.displayName ?? ObjectNames.NicifyVariableName(field.Name)));
            }
        }

        public GUIContent GetLabel(int index)
        {
            return _labels[index];
        }

        public bool IsOn(Enum value, int index)
        {
            long current = ToLong(value);
            long option = _values[index];

            // "None" is only on when nothing else is.
            return _isFlags && option != 0
                ? (current & option) == option
                : current == option;
        }

        public object Toggle(Enum value, int index)
        {
            long option = _values[index];

            if (!_isFlags || option == 0)
                return Enum.ToObject(_type, option);

            long current = ToLong(value);
            return Enum.ToObject(_type, IsOn(value, index) ? current & ~option : current | option);
        }

        private static long ToLong(object value)
        {
            return Enum.GetUnderlyingType(value.GetType()) == typeof(ulong)
                ? unchecked((long)Convert.ToUInt64(value))
                : Convert.ToInt64(value);
        }
    }
}
