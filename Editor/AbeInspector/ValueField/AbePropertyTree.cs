using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class AbePropertyTree : IDisposable
    {
        private readonly List<AbeProperty> _roots =
            new List<AbeProperty>();

        private readonly List<AbePropertyProcessor>
            _processors;

        private readonly List<AbeStateUpdater>
            _stateUpdaters;

        private readonly Dictionary<string, SavedBool>
            _savedBools =
                new Dictionary<string, SavedBool>();

        private readonly string _stateKeyPrefix;

        // Actions that change the structure, such as removing a list element. They run
        // after drawing, so the controls of the current GUI event stay the same.
        private readonly List<Action> _deferredActions =
            new List<Action>();

        // Edited property -> true when the value was written past the SerializedObject.
        private readonly Dictionary<AbeProperty, bool> _changedProperties =
            new Dictionary<AbeProperty, bool>();

        public SerializedObject SerializedObject { get; }

        public UnityEngine.Object[] Targets { get; }

        public UnityEngine.Object Target { get; }

        /// <summary>Goes up whenever values may have changed. Used to refresh caches.</summary>
        internal int DrawVersion { get; private set; }

        /// <summary>True outside of GUI code and during the Layout event.</summary>
        internal bool IsLayoutPass =>
            Event.current == null ||
            Event.current.type == EventType.Layout;

        /// <summary>
        /// True when some values are not serialized. They can change at any time in play
        /// mode without Unity noticing.
        /// </summary>
        internal bool HasLiveValues { get; private set; }

        private bool _isDisposed;

        public Type TargetType =>
            Target?.GetType();

        public IReadOnlyList<AbeProperty> RootProperties =>
            _roots;

        public AbePropertyTree(
            SerializedObject serializedObject)
        {
            SerializedObject =
                serializedObject
                ?? throw new ArgumentNullException(
                    nameof(serializedObject));

            // Both create a new object on every call.
            Targets =
                SerializedObject.targetObjects;

            Target =
                SerializedObject.targetObject;

            _stateKeyPrefix =
                BuildStateKeyPrefix(
                    SerializedObject.targetObjects);

            _processors =
                AbePropertyProcessorLocator.CreateAll();

            _stateUpdaters =
                AbeStateUpdaterLocator.CreateAll();

            Build();
        }

        // ================================================================
        // Draw Lifecycle
        // ================================================================

        public void BeginDraw()
        {
            SerializedObject.Update();

            DrawVersion++;

            if (IsLayoutPass)
            {
                for (int i = 0;
                     i < _roots.Count;
                     i++)
                {
                    _roots[i].RefreshStructure();
                }
            }
        }

        public void Draw()
        {
            for (int i = 0;
                 i < _roots.Count;
                 i++)
            {
                AbeProperty property =
                    _roots[i];

                if (property == null)
                {
                    continue;
                }

                property.Draw();
            }
        }

        public void EndDraw()
        {
            bool applied =
                SerializedObject.ApplyModifiedProperties();

            if (_deferredActions.Count > 0)
            {
                Action[] actions =
                    _deferredActions.ToArray();

                _deferredActions.Clear();

                for (int i = 0;
                     i < actions.Length;
                     i++)
                {
                    actions[i]();
                }

                applied |=
                    SerializedObject.ApplyModifiedProperties();
            }

            DrawVersion++;

            InvokeValueChanged(
                applied);
        }

        /// <summary>
        /// Runs an action after the current GUI event is drawn. Use it from drawers for
        /// everything that adds, removes or moves properties.
        /// </summary>
        public void Defer(
            Action action)
        {
            if (action != null)
            {
                _deferredActions.Add(
                    action);
            }
        }

        /// <summary>
        /// Runs a change that comes from outside of the Inspector, for example from a popup
        /// window. It gets undo and OnValueChanged like any other edit.
        /// </summary>
        public void ApplyChange(
            Action action)
        {
            // The selection can change while the popup is still open.
            if (_isDisposed ||
                Target == null)
            {
                return;
            }

            SerializedObject.Update();
            action();

            bool applied =
                SerializedObject.ApplyModifiedProperties();

            DrawVersion++;

            InvokeValueChanged(
                applied);

            UnityEditorInternal.InternalEditorUtility
                .RepaintAllViews();
        }

        // ================================================================
        // Value Changed
        // ================================================================

        /// <summary>
        /// Called when a value is set from code. direct is true when the value is already
        /// in the object, so that ApplyModifiedProperties will not report it.
        /// </summary>
        internal void NotifyChanged(
            AbeProperty property,
            bool direct)
        {
            for (AbeProperty current = property;
                 current != null;
                 current = current.Parent)
            {
                MarkChanged(
                    current,
                    direct);
            }
        }

        /// <summary>
        /// Called when a control inside of the property reported a change. This includes
        /// foldouts, so it only counts when the SerializedObject was modified as well.
        /// </summary>
        internal void NotifyDrawChanged(
            AbeProperty property)
        {
            MarkChanged(
                property,
                false);
        }

        private void MarkChanged(
            AbeProperty property,
            bool direct)
        {
            if (!property.HasAttribute<OnValueChangedAttribute>())
            {
                return;
            }

            _changedProperties.TryGetValue(
                property,
                out bool wasDirect);

            _changedProperties[property] =
                wasDirect || direct;
        }

        private void InvokeValueChanged(
            bool applied)
        {
            if (_changedProperties.Count == 0)
            {
                return;
            }

            KeyValuePair<AbeProperty, bool>[] changed =
                new KeyValuePair<AbeProperty, bool>[_changedProperties.Count];

            ((ICollection<KeyValuePair<AbeProperty, bool>>)_changedProperties)
                .CopyTo(
                    changed,
                    0);

            _changedProperties.Clear();

            for (int i = 0;
                 i < changed.Length;
                 i++)
            {
                if (applied ||
                    changed[i].Value)
                {
                    AbeValueChangedInvoker.Invoke(
                        changed[i].Key);
                }
            }
        }

        // ================================================================
        // Runtime Property Processing
        // ================================================================

        /// <summary>Updates visibility, limits and messages of one property.</summary>
        internal void UpdateRuntimeState(
            AbeProperty property)
        {
            UpdateState(
                property);

            if (!property.State.Visible)
            {
                return;
            }

            AbeValidatorProcessor.Constrain(
                property);

            AbeValidatorProcessor.Validate(
                property);

            property.State.HasMultipleDifferentValues =
                property.HasMixedValue;
        }

        internal void UpdateState(
            AbeProperty property)
        {
            if (property == null)
            {
                return;
            }

            property.State.Reset();

            for (int i = 0;
                 i < _stateUpdaters.Count;
                 i++)
            {
                AbeStateUpdater updater =
                    _stateUpdaters[i];

                if (updater == null)
                {
                    continue;
                }

                updater.Update(
                    property);
            }
        }

        // ================================================================
        // UI State
        // ================================================================

        internal string GetStateKey(
            string propertyKey,
            string stateKey)
        {
            return _stateKeyPrefix
                   + "|"
                   + propertyKey
                   + "|"
                   + stateKey;
        }

        internal SavedBool GetSavedBool(
            string propertyKey,
            string stateKey,
            bool defaultValue)
        {
            string key =
                GetStateKey(
                    propertyKey,
                    stateKey);

            if (_savedBools.TryGetValue(
                key,
                out SavedBool value))
            {
                return value;
            }

            value =
                new SavedBool(
                    key,
                    defaultValue);

            _savedBools.Add(
                key,
                value);

            return value;
        }

        internal void ClearSavedBools(
            string propertyKey)
        {
            if (string.IsNullOrEmpty(
                propertyKey))
            {
                return;
            }

            string prefix =
                _stateKeyPrefix
                + "|"
                + propertyKey
                + "|";

            List<string> keysToRemove =
                new List<string>();

            foreach (string key in _savedBools.Keys)
            {
                if (key.StartsWith(
                    prefix,
                    StringComparison.Ordinal))
                {
                    keysToRemove.Add(
                        key);
                }
            }

            for (int i = 0;
                 i < keysToRemove.Count;
                 i++)
            {
                _savedBools.Remove(
                    keysToRemove[i]);
            }
        }

        private static string BuildStateKeyPrefix(
            IEnumerable<UnityEngine.Object> targets)
        {
            if (targets == null)
            {
                return "Abe:none";
            }

#if UNITY_6000_3_OR_NEWER
            List<EntityId> ids =
                new List<EntityId>();
#else
            List<int> ids =
                new List<int>();
#endif

            foreach (UnityEngine.Object target
                     in targets)
            {
                if (target == null)
                {
                    continue;
                }

#if UNITY_6000_3_OR_NEWER
                ids.Add(
                    target.GetEntityId());
#else
                ids.Add(
                    target.GetInstanceID());
#endif
            }

            ids.Sort();

            if (ids.Count == 0)
            {
                return "Abe:none";
            }

            return "Abe:"
                   + string.Join(
                       ",",
                       ids);
        }

        // ================================================================
        // Build
        // ================================================================

        public void Rebuild()
        {
            Build();
        }

        private void Build()
        {
            for (int i = 0;
                 i < _roots.Count;
                 i++)
            {
                _roots[i].Dispose();
            }

            _roots.Clear();

            BuildSerializedRoots();

            int serializedCount =
                _roots.Count;

            BuildNonSerializedFields();
            BuildNativeProperties();

            HasLiveValues =
                _roots.Count > serializedCount;

            BuildMethods();

            ProcessProperties(
                _roots);
        }

        // ================================================================
        // Property Processing
        // ================================================================

        internal void ProcessProperties(
            List<AbeProperty> properties)
        {
            if (properties == null ||
                properties.Count == 0)
            {
                return;
            }

            for (int i = 0;
                 i < _processors.Count;
                 i++)
            {
                AbePropertyProcessor processor =
                    _processors[i];

                if (processor == null)
                {
                    continue;
                }

                processor.Process(
                    this,
                    properties);
            }
        }

        // ================================================================
        // Serialized
        // ================================================================

        private void BuildSerializedRoots()
        {
            SerializedProperty iterator =
                SerializedObject.GetIterator();

            if (!iterator.NextVisible(true))
            {
                return;
            }

            do
            {
                if (iterator.depth != 0)
                {
                    continue;
                }

                SerializedProperty copy =
                    iterator.Copy();

                MemberInfo member =
                    AbeReflectionUtility.FindMember(
                        TargetType,
                        copy.propertyPath);

                _roots.Add(
                    AbeProperty.CreateSerialized(
                        this,
                        copy,
                        member));

            } while (iterator.NextVisible(false));
        }

        // ================================================================
        // Non Serialized Fields
        // ================================================================

        private void BuildNonSerializedFields()
        {
            if (Target == null)
            {
                return;
            }

            IEnumerable<FieldInfo> fields =
                AbeReflectionUtility.GetAllFields(
                    Target);

            foreach (FieldInfo field in fields)
            {
                if (field == null)
                {
                    continue;
                }

                if (!AbeAttributeUtility
                    .ShowsNonSerializedField(field))
                {
                    continue;
                }

                if (SerializedObject.FindProperty(
                        field.Name) != null)
                {
                    continue;
                }

                if (field.Name.Contains(
                    "k__BackingField"))
                {
                    continue;
                }

                _roots.Add(
                    AbeProperty.CreateNonSerializedField(
                        this,
                        field));
            }
        }

        // ================================================================
        // Native Properties
        // ================================================================

        private void BuildNativeProperties()
        {
            if (Target == null)
            {
                return;
            }

            IEnumerable<PropertyInfo> properties =
                AbeReflectionUtility.GetAllProperties(
                    Target);

            foreach (PropertyInfo property in properties)
            {
                if (property == null)
                {
                    continue;
                }

                if (property.GetIndexParameters().Length > 0)
                {
                    continue;
                }

                if (!AbeAttributeUtility
                    .HasAbeAttribute(property))
                {
                    continue;
                }

                _roots.Add(
                    AbeProperty.CreateNativeProperty(
                        this,
                        property));
            }
        }

        // ================================================================
        // Methods
        // ================================================================

        private void BuildMethods()
        {
            if (Target == null)
            {
                return;
            }

            IEnumerable<MethodInfo> methods =
                AbeReflectionUtility.GetAllMethods(
                    Target);

            foreach (MethodInfo method in methods)
            {
                if (method == null)
                {
                    continue;
                }

                if (method.IsSpecialName)
                {
                    continue;
                }

                if (!AbeAttributeUtility
                    .HasAbeAttribute(method))
                {
                    continue;
                }

                _roots.Add(
                    AbeProperty.CreateMethod(
                        this,
                        method));
            }
        }

        // ================================================================
        // Mutable Roots
        // ================================================================

        internal List<AbeProperty> GetMutableRoots()
        {
            return _roots;
        }

        // ================================================================
        // Dispose
        // ================================================================

        public void Dispose()
        {
            _isDisposed = true;

            for (int i = 0;
                 i < _roots.Count;
                 i++)
            {
                AbeProperty property =
                    _roots[i];

                if (property == null)
                {
                    continue;
                }

                property.Dispose();
            }

            _roots.Clear();

            _savedBools.Clear();
            _deferredActions.Clear();
            _changedProperties.Clear();
        }
    }
}