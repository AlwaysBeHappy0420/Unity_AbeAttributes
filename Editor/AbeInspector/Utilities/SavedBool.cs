#if UNITY_EDITOR

using UnityEditor;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Remembers a foldout until the editor closes. The key contains the id of the object,
    /// which is not stable between sessions, so saving it for longer would only pile up
    /// entries that are never read again.
    /// </summary>
    internal sealed class SavedBool
    {
        private readonly string _name;
        private bool _value;

        public bool value
        {
            get
            {
                return _value;
            }
            set
            {
                if (_value == value)
                {
                    return;
                }

                _value = value;

                SessionState.SetBool(
                    _name,
                    value);
            }
        }

        public SavedBool(
            string name,
            bool defaultValue)
        {
            _name =
                name;

            _value =
                SessionState.GetBool(
                    name,
                    defaultValue);
        }
    }
}

#endif