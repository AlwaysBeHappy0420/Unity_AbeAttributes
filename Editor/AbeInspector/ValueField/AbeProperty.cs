using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;


namespace AbeAttributes.Editor
{


    public sealed class AbeProperty
    {
        private readonly List<Attribute> _attributes =
            new List<Attribute>();

        // Only for groups: the member that opened the group.
        private readonly AbeProperty _groupOwner;

        private readonly int _collectionIndex = -1;

        private List<AbeProperty> _children;

        private AbeStructureToken _childrenToken;

        private AbeDrawer _drawerChain;

        private GUIContent _defaultLabel;

        private PropertyAttribute[] _decorators;

        // Answers that need reflection and never change for a member.
        private bool? _hasUnityAttributeDrawer;

        private bool? _isReferenceField;

        private object _targetObject;

        private int _targetObjectVersion = -1;

        private bool _stateIsValid;

        internal readonly string StructureKey;

        public AbePropertyTree Tree { get; }

        public AbeProperty Parent { get; internal set; }

        public AbePropertyKind Kind { get; }

        public SerializedProperty SerializedProperty { get; }

        public InspectorPropertyInfo Info { get; }

        internal AbeValueEntry ValueEntry { get; }

        public AbePropertyState State { get; } =
            new AbePropertyState();

        public AbePropertyContext Context { get; }

        public IReadOnlyList<Attribute> Attributes =>
            _attributes;

        public IReadOnlyList<AbeProperty> Children =>
            GetChildren();

        public bool IsGroup =>
            Kind == AbePropertyKind.Group;

        public bool IsNativeCollectionElement =>
            Kind ==
            AbePropertyKind.NativeCollectionElement;

        public string Name =>
            Info?.Name
            ?? SerializedProperty?.name
            ?? string.Empty;

        /// <summary>
        /// The object that contains this property. For a collection element it is the
        /// element itself, see <see cref="OwnerObject"/>.
        /// Resolved again for every event, because structs are copied when they are read
        /// and Unity can replace nested objects after an undo or a reload.
        /// </summary>
        public object TargetObject
        {
            get
            {
                if (_targetObjectVersion != Tree.DrawVersion)
                {
                    _targetObject =
                        ResolveTargetObject();

                    _targetObjectVersion =
                        Tree.DrawVersion;
                }

                return _targetObject;
            }
        }

        /// <summary>
        /// The object that declares the member with the attributes of this property.
        /// Names in attributes, such as the condition of ShowIf, refer to its members.
        /// </summary>
        public object OwnerObject =>
            IsCollectionElement
                ? Parent?.OwnerObject
                : TargetObject;

        public Type ValueType =>
            ValueEntry.ValueType;

        public bool CanWrite =>
            ValueEntry.CanWrite;

        /// <summary>True when several objects are selected and their values differ.</summary>
        public bool HasMixedValue =>
            ValueEntry.HasMultipleDifferentValues;

        public bool IsCollectionElement { get; private set; }

        public bool IsCollection =>
            SerializedProperty != null
                ? AbeCollectionUtility.IsSerializedCollection(
                    SerializedProperty)
                : !IsGroup &&
                  Kind != AbePropertyKind.Method &&
                  AbeCollectionUtility.IsCollectionType(
                      ValueType);

        internal bool IsHiddenInInspector { get; }

        /// <summary>The [Header] and [Space] attributes of the member, in order.</summary>
        internal IReadOnlyList<PropertyAttribute> Decorators =>
            _decorators ??=
                Info.MemberInfo == null
                    ? Array.Empty<PropertyAttribute>()
                    : Info.MemberInfo
                        .GetCustomAttributes<PropertyAttribute>(true)
                        .Where(
                            attribute =>
                                attribute is HeaderAttribute ||
                                attribute is SpaceAttribute)
                        .OrderBy(
                            attribute => attribute.order)
                        .ToArray();

        internal int CollectionIndex =>
            _collectionIndex;

        public GUIContent DefaultLabel
        {
            get
            {
                if (_defaultLabel == null)
                {
                    _defaultLabel =
                        new GUIContent(
                            SerializedProperty != null
                                ? SerializedProperty.displayName
                                : GetNativeLabel(),
                            GetTooltip());
                }
                else if (IsCollectionElement &&
                         SerializedProperty != null)
                {
                    // Unity names elements after their first string field.
                    _defaultLabel.text =
                        SerializedProperty.displayName;
                }

                return _defaultLabel;
            }
        }

        private string GetNativeLabel()
        {
            return IsGroup || IsCollectionElement
                ? Name
                : ObjectNames.NicifyVariableName(
                    Name);
        }

        private string GetTooltip()
        {
            string tooltip =
                Info.MemberInfo?
                    .GetCustomAttribute<TooltipAttribute>(true)?
                    .tooltip;

            return tooltip
                   ?? SerializedProperty?.tooltip
                   ?? string.Empty;
        }

        private AbeProperty(
            AbePropertyTree tree,
            AbePropertyKind kind,
            SerializedProperty serializedProperty,
            MemberInfo memberInfo,
            Type valueType,
            string structureKey,
            IEnumerable<Attribute> attributes,
            string fallbackName = null,
            int collectionIndex = -1,
            AbeProperty groupOwner = null)
        {
            Tree =
                tree;

            Kind =
                kind;

            SerializedProperty =
                serializedProperty;

            Info =
                new InspectorPropertyInfo(
                    memberInfo,
                    valueType,
                    serializedProperty?.displayName
                    ?? fallbackName
                    ?? structureKey);

            ValueEntry =
                new AbeValueEntry(
                    this,
                    Info.ValueType);

            StructureKey =
                structureKey;

            _groupOwner =
                groupOwner;

            IsHiddenInInspector =
                memberInfo != null &&
                memberInfo.IsDefined(
                    typeof(HideInInspector),
                    true);

            _collectionIndex =
                collectionIndex;

            Context =
                new AbePropertyContext(
                    tree,
                    structureKey);

            if (attributes != null)
            {
                _attributes.AddRange(
                    attributes);
            }
        }

        // ================================================================
        // Factory
        // ================================================================

        internal static AbeProperty CreateSerialized(
            AbePropertyTree tree,
            SerializedProperty property,
            MemberInfo memberInfo)
        {
            SerializedProperty copy =
                property.Copy();

            string key =
                "serialized:"
                + copy.propertyPath;

            return new AbeProperty(
                tree,
                AbePropertyKind.Serialized,
                copy,
                memberInfo,
                memberInfo != null
                    ? AbeReflectionUtility.GetMemberType(
                        memberInfo)
                    : GetFallbackSerializedType(copy),
                key,
                memberInfo != null
                    ? AbeAttributeUtility
                        .GetAbeAttributes(
                            memberInfo)
                    : null);
        }

        private static AbeProperty CreateSerializedCollectionElement(
            AbeProperty parent,
            SerializedProperty element,
            int index,
            Type elementType)
        {
            SerializedProperty copy =
                element.Copy();

            string key =
                "serialized:"
                + copy.propertyPath;

            return new AbeProperty(
                parent.Tree,
                AbePropertyKind.Serialized,
                copy,
                null,
                elementType ?? typeof(object),
                key,
                GetCollectionElementAttributes(parent),
                "Element " + index)
            {
                IsCollectionElement = true
            };
        }

        private static IEnumerable<Attribute>
            GetCollectionElementAttributes(
                AbeProperty parent)
        {
            IReadOnlyList<Attribute> attributes =
                parent.Attributes;

            if (attributes == null ||
                attributes.Count == 0)
            {
                yield break;
            }

            for (int i = 0;
                 i < attributes.Count;
                 i++)
            {
                Attribute attribute =
                    attributes[i];

                if (attribute is AbeAttributes.AbeAttribute abeAttribute &&
                    abeAttribute.ApplyToCollectionElement)
                {
                    yield return attribute;
                }
            }
        }

        internal static AbeProperty
            CreateNonSerializedField(
                AbePropertyTree tree,
                FieldInfo field)
        {
            return CreateNonSerializedField(
                tree,
                field,
                "field:"
                + GetFieldStructureName(
                    field));
        }

        private static AbeProperty
            CreateNonSerializedField(
                AbePropertyTree tree,
                FieldInfo field,
                string structureKey)
        {
            return new AbeProperty(
                tree,
                AbePropertyKind.NonSerializedField,
                null,
                field,
                field.FieldType,
                structureKey,
                AbeAttributeUtility
                    .GetAbeAttributes(field));
        }

        internal static AbeProperty
            CreateNativeProperty(
                AbePropertyTree tree,
                PropertyInfo property)
        {
            return CreateNativeProperty(
                tree,
                property,
                "property:"
                + GetMemberStructureName(
                    property));
        }

        private static AbeProperty
            CreateNativeProperty(
                AbePropertyTree tree,
                PropertyInfo property,
                string structureKey)
        {
            return new AbeProperty(
                tree,
                AbePropertyKind.NativeProperty,
                null,
                property,
                property.PropertyType,
                structureKey,
                AbeAttributeUtility
                    .GetAbeAttributes(property));
        }

        internal static AbeProperty
            CreateMethod(
                AbePropertyTree tree,
                MethodInfo method)
        {
            return CreateMethod(
                tree,
                method,
                "method:"
                + GetMethodStructureName(
                    method));
        }

        private static AbeProperty
            CreateMethod(
                AbePropertyTree tree,
                MethodInfo method,
                string structureKey)
        {
            return new AbeProperty(
                tree,
                AbePropertyKind.Method,
                null,
                method,
                method.ReturnType,
                structureKey,
                AbeAttributeUtility
                    .GetAbeAttributes(
                        method));
        }

        private static AbeProperty
            CreateNativeCollectionElement(
                AbeProperty parent,
                int index,
                Type valueType)
        {
            string key =
                parent.StructureKey
                + "/element:"
                + index;

            return new AbeProperty(
                parent.Tree,
                AbePropertyKind.NativeCollectionElement,
                null,
                null,
                valueType ?? typeof(object),
                key,
                GetCollectionElementAttributes(parent),
                "Element " + index,
                index)
            {
                IsCollectionElement = true
            };
        }

        internal static AbeProperty CreateGroup(
            AbePropertyTree tree,
            AbeGroupAttribute groupAttribute,
            string structureKey,
            AbeProperty groupOwner)
        {
            return new AbeProperty(
                tree,
                AbePropertyKind.Group,
                null,
                null,
                typeof(void),
                structureKey,
                new[] { (Attribute)groupAttribute },
                groupAttribute.Name,
                groupOwner: groupOwner);
        }

        // ================================================================
        // Attributes
        // ================================================================

        public T GetAttribute<T>()
            where T : Attribute
        {
            for (int i = 0;
                 i < _attributes.Count;
                 i++)
            {
                if (_attributes[i] is T typed)
                {
                    return typed;
                }
            }

            return null;
        }

        public bool HasAttribute<T>()
            where T : Attribute
        {
            return GetAttribute<T>() != null;
        }

        public void AddAttribute(
            Attribute attribute)
        {
            if (attribute == null)
            {
                return;
            }

            if (attribute
                is AbeAttributes.AbeAttribute)
            {
                _attributes.Add(
                    attribute);

                DisposeDrawers();
            }
        }

        // ================================================================
        // Value
        // ================================================================

        /// <summary>Returns the value of the first selected object.</summary>
        public object GetValue()
        {
            return ValueEntry.GetValue();
        }

        /// <summary>
        /// Returns the value of the first selected object, or the default value when it
        /// has another type.
        /// </summary>
        public T GetValue<T>()
        {
            return ValueEntry.TryGetValue(
                out T value)
                ? value
                : default;
        }

        /// <summary>Returns one value for each selected object.</summary>
        public object[] GetValues()
        {
            return ValueEntry.GetValues();
        }

        /// <summary>Sets the value on every selected object, with undo.</summary>
        public void SetValue(
            object value)
        {
            ValueEntry.SetValue(
                value);
        }

        // ================================================================
        // Owner
        // ================================================================

        private object ResolveTargetObject()
        {
            if (Kind == AbePropertyKind.NativeCollectionElement)
            {
                return ValueEntry.GetValueForTarget(
                    Tree.Target);
            }

            return ResolveContainer(
                Tree.Target);
        }

        /// <summary>Same as <see cref="OwnerObject"/>, for one of the selected objects.</summary>
        internal object ResolveOwner(
            UnityEngine.Object target)
        {
            return IsCollectionElement
                ? Parent?.ResolveOwner(target)
                : ResolveContainer(target);
        }

        private object ResolveContainer(
            UnityEngine.Object target)
        {
            if (_groupOwner != null)
            {
                return _groupOwner.ResolveContainer(
                    target);
            }

            if (SerializedProperty != null)
            {
                return AbeReflectionUtility.GetParentObject(
                    target,
                    SerializedProperty.propertyPath);
            }

            return ValueEntry.ResolveOwnerForTarget(
                target);
        }

        // ================================================================
        // Draw
        // ================================================================

        public void Draw(
            GUIContent label = null)
        {
            // Unity sends a Layout event before every other event. Conditions and
            // validation only run there, so both events see the same set of controls.
            if (!_stateIsValid ||
                Tree.IsLayoutPass)
            {
                Tree.UpdateRuntimeState(
                    this);

                _stateIsValid = true;
            }

            if (!State.Visible)
            {
                return;
            }

            AbeEditorGUI.DrawMessages(
                State.Messages);

            label ??= DefaultLabel;

            using (new EditorGUI.DisabledScope(
                !State.Enabled))
            {
                _drawerChain ??=
                    AbeDrawerLocator
                        .CreateChain(this);

                EditorGUI.BeginChangeCheck();

                _drawerChain.Draw(
                    this,
                    label);

                if (EditorGUI.EndChangeCheck())
                {
                    // Limits such as MinValue apply right away, so callbacks never see
                    // a value outside of them.
                    AbeValidatorProcessor.Constrain(
                        this);

                    Tree.NotifyDrawChanged(
                        this);
                }
            }
        }

        // ================================================================
        // Children
        // ================================================================

        internal void AddChild(
            AbeProperty child)
        {
            if (child == null)
            {
                return;
            }

            child.Parent =
                this;

            if (_children == null)
            {
                _children =
                    new List<AbeProperty>();
            }

            _children.Add(
                child);
        }

        internal void ClearChildren()
        {
            // The children of a group are assigned by the group processor and cannot be
            // built again from the group itself.
            if (IsGroup ||
                _children == null)
            {
                return;
            }

            for (int i = 0;
                 i < _children.Count;
                 i++)
            {
                _children[i].Dispose();
            }

            _children = null;
        }

        /// <summary>
        /// Releases drawers that hold editor resources, such as an embedded Inspector.
        /// </summary>
        internal void Dispose()
        {
            DisposeDrawers();

            if (_children == null)
            {
                return;
            }

            for (int i = 0;
                 i < _children.Count;
                 i++)
            {
                _children[i].Dispose();
            }

            _children = null;
        }

        private void DisposeDrawers()
        {
            for (AbeDrawer drawer = _drawerChain;
                 drawer != null;
                 drawer = drawer.Next)
            {
                (drawer as IDisposable)?.Dispose();
            }

            _drawerChain = null;
        }

        /// <summary>
        /// True when the children must be drawn one by one because something inside of
        /// this value uses Abe. Otherwise Unity draws the whole value.
        /// </summary>
        internal bool DrawsAbeChildren
        {
            get
            {
                if (SerializedProperty == null)
                {
                    return false;
                }

                if (IsCollection)
                {
                    return AppliesAttributesToElements() ||
                           HasAttribute<TableListAttribute>() ||
                           AbeTypeUsage.NeedsAbe(
                               AbeCollectionUtility.GetElementType(
                                   ValueType)) ||
                           HasReferenceElements();
                }

                Type type = ValueType;

                switch (SerializedProperty.propertyType)
                {
                    case SerializedPropertyType.Generic:
                        break;

                    case SerializedPropertyType.ManagedReference:
                        type = ValueEntry.GetValue()?.GetType();
                        break;

                    default:
                        return false;
                }

                return AbeTypeUsage.NeedsAbe(type) &&
                       !AbeUnityDrawerUtility.HasTypeDrawer(type) &&
                       !(_hasUnityAttributeDrawer ??=
                           AbeUnityDrawerUtility.HasAttributeDrawer(
                               Info.MemberInfo));
            }
        }

        private bool AppliesAttributesToElements()
        {
            for (int i = 0;
                 i < _attributes.Count;
                 i++)
            {
                if (_attributes[i] is AbeAttributes.AbeAttribute attribute &&
                    attribute.ApplyToCollectionElement)
                {
                    return true;
                }
            }

            return false;
        }

        // Elements of a [SerializeReference] list can be any subclass, so look at what is
        // stored instead of the declared type.
        private bool HasReferenceElements()
        {
            _isReferenceField ??=
                Info.MemberInfo != null &&
                Info.MemberInfo.IsDefined(
                    typeof(SerializeReference),
                    true);

            if (!_isReferenceField.Value)
            {
                return false;
            }

            object collection =
                ValueEntry.GetValue();

            int count =
                AbeCollectionUtility.GetCount(
                    collection);

            for (int i = 0;
                 i < count;
                 i++)
            {
                if (AbeTypeUsage.NeedsAbe(
                    AbeCollectionUtility.GetElement(
                        collection,
                        i)?.GetType()))
                {
                    return true;
                }
            }

            return false;
        }

        // ================================================================
        // Structure
        //
        // Children are built once and reused. They only become wrong when a
        // list changes its size or a value changes its concrete type, so it
        // is enough to compare that for the children that exist.
        // ================================================================

        internal void RefreshStructure()
        {
            if (_children == null)
            {
                return;
            }

            if (!IsGroup &&
                !_childrenToken.Equals(
                    GetStructureToken()))
            {
                ClearChildren();
                return;
            }

            for (int i = 0;
                 i < _children.Count;
                 i++)
            {
                _children[i].RefreshStructure();
            }
        }

        private AbeStructureToken GetStructureToken()
        {
            if (SerializedProperty != null)
            {
                if (IsCollection)
                {
                    return new AbeStructureToken(
                        SerializedProperty.arraySize,
                        null);
                }

                return SerializedProperty.propertyType ==
                       SerializedPropertyType.ManagedReference
                    ? new AbeStructureToken(
                        0,
                        SerializedProperty.managedReferenceFullTypename)
                    : default;
            }

            if (IsGroup ||
                Kind == AbePropertyKind.Method)
            {
                return default;
            }

            object value =
                ValueEntry.GetValue();

            return IsCollection
                ? new AbeStructureToken(
                    AbeCollectionUtility.GetCount(value),
                    null)
                : new AbeStructureToken(
                    0,
                    value?.GetType());
        }

        private readonly struct AbeStructureToken
            : IEquatable<AbeStructureToken>
        {
            private readonly int _count;
            private readonly object _type;

            public AbeStructureToken(
                int count,
                object type)
            {
                _count = count;
                _type = type;
            }

            public bool Equals(
                AbeStructureToken other)
            {
                return _count == other._count &&
                       Equals(_type, other._type);
            }
        }

        private List<AbeProperty>
            GetChildren()
        {
            if (_children != null)
            {
                return _children;
            }

            _childrenToken =
                GetStructureToken();

            _children =
                BuildChildren();

            for (int i = 0;
                 i < _children.Count;
                 i++)
            {
                _children[i].Parent =
                    this;
            }

            // ============================================================
            // Structural processing.
            // ============================================================

            Tree.ProcessProperties(
                _children);

            // GroupProcessor may have replaced normal children with
            // Group nodes, so assign Parent again to final top-level
            // children.
            for (int i = 0;
                 i < _children.Count;
                 i++)
            {
                _children[i].Parent =
                    this;
            }

            return _children;
        }

        private List<AbeProperty>
            BuildChildren()
        {
            switch (Kind)
            {
                case AbePropertyKind.Serialized:
                    return BuildSerializedChildren();

                case AbePropertyKind.NonSerializedField:
                case AbePropertyKind.NativeProperty:
                case AbePropertyKind.NativeCollectionElement:
                    {
                        object value =
                            ValueEntry.GetValue();

                        if (AbeCollectionUtility
                            .IsCollectionType(
                                ValueEntry.ValueType))
                        {
                            return BuildNativeCollectionChildren(
                                value);
                        }

                        return BuildObjectChildren(
                            value);
                    }

                case AbePropertyKind.Method:
                    return new List<AbeProperty>();

                case AbePropertyKind.Group:
                    return new List<AbeProperty>();

                default:
                    return new List<AbeProperty>();
            }
        }

        // ================================================================
        // Serialized Children
        // ================================================================

        private List<AbeProperty>
            BuildSerializedChildren()
        {
            List<AbeProperty> result =
                new List<AbeProperty>();

            if (SerializedProperty == null)
            {
                return result;
            }

            if (SerializedProperty.propertyPath ==
                "m_Script")
            {
                return result;
            }

            if (AbeCollectionUtility
                .IsSerializedCollection(
                    SerializedProperty))
            {
                int count =
                    SerializedProperty.arraySize;

                Type elementType =
                    AbeCollectionUtility
                        .GetElementType(
                            ValueEntry.ValueType);

                for (int i = 0;
                     i < count;
                     i++)
                {
                    SerializedProperty element =
                        SerializedProperty
                            .GetArrayElementAtIndex(i)
                            .Copy();

                    AbeProperty child =
                        CreateSerializedCollectionElement(
                            this,
                            element,
                            i,
                            elementType);

                    result.Add(
                        child);
                }

                return result;
            }

            SerializedProperty iterator =
                SerializedProperty.Copy();

            SerializedProperty end =
                SerializedProperty.GetEndProperty();

            int parentDepth =
                SerializedProperty.depth;

            object value =
                ValueEntry.GetValue();

            // The declared type is wrong for [SerializeReference] fields.
            Type containerType =
                value?.GetType()
                ?? ValueType;

            HashSet<string> serializedNames =
                new HashSet<string>();

            if (iterator.Next(true))
            {
                while (!SerializedProperty.EqualContents(
                    iterator,
                    end))
                {
                    if (iterator.depth <= parentDepth)
                    {
                        break;
                    }

                    if (iterator.depth ==
                        parentDepth + 1)
                    {
                        SerializedProperty childProperty =
                            iterator.Copy();

                        MemberInfo member =
                            AbeReflectionUtility.FindField(
                                containerType,
                                childProperty.name);

                        serializedNames.Add(
                            childProperty.name);

                        AbeProperty child =
                            CreateSerialized(
                                Tree,
                                childProperty,
                                member);

                        result.Add(
                            child);
                    }

                    if (!iterator.Next(false))
                    {
                        break;
                    }
                }
            }

            AddNestedObjectMembers(
                result,
                value,
                serializedNames);

            return result;
        }

        // ================================================================
        // Native Collection Children
        // ================================================================

        private List<AbeProperty>
            BuildNativeCollectionChildren(
                object collection)
        {
            List<AbeProperty> result =
                new List<AbeProperty>();

            if (collection == null)
            {
                return result;
            }

            int count =
                AbeCollectionUtility
                    .GetCount(
                        collection);

            if (count <= 0)
            {
                return result;
            }

            Type elementType =
                AbeCollectionUtility
                    .GetElementType(
                        ValueEntry.ValueType);

            for (int i = 0;
                 i < count;
                 i++)
            {
                object element =
                    AbeCollectionUtility
                        .GetElement(
                            collection,
                            i);

                Type actualElementType =
                    elementType;

                if (actualElementType == null &&
                    element != null)
                {
                    actualElementType =
                        element.GetType();
                }

                result.Add(
                    CreateNativeCollectionElement(
                        this,
                        i,
                        actualElementType));
            }

            return result;
        }

        // ================================================================
        // Nested Object
        // ================================================================

        private List<AbeProperty>
            BuildObjectChildren(
                object target)
        {
            List<AbeProperty> result =
                new List<AbeProperty>();

            AddNestedObjectMembers(
                result,
                target,
                null);

            return result;
        }

        private void AddNestedObjectMembers(
            List<AbeProperty> result,
            object target,
            HashSet<string> serializedNames)
        {
            if (result == null ||
                target == null)
            {
                return;
            }

            if (!CanInspectNestedObject(
                target))
            {
                return;
            }

            if (IsReferenceInParentChain(
                target))
            {
                return;
            }

            AddNestedFields(
                result,
                target,
                serializedNames);

            AddNestedNativeProperties(
                result,
                target);

            AddNestedMethods(
                result,
                target);
        }

        // ================================================================
        // Nested Fields
        // ================================================================

        // serializedNames is null when Unity does not serialize the container. Then all
        // public fields are shown. Otherwise Unity already lists the serialized fields and
        // only those that ask for it are added.
        private void AddNestedFields(
            List<AbeProperty> result,
            object target,
            HashSet<string> serializedNames)
        {
            IEnumerable<FieldInfo> fields =
                AbeReflectionUtility.GetAllFields(
                    target);

            foreach (FieldInfo field in fields)
            {
                if (field == null)
                {
                    continue;
                }

                if (field.IsStatic)
                {
                    continue;
                }

                if (field.Name.Contains(
                        "k__BackingField"))
                {
                    continue;
                }

                if (serializedNames != null)
                {
                    if (serializedNames.Contains(field.Name) ||
                        !AbeAttributeUtility.ShowsNonSerializedField(field))
                    {
                        continue;
                    }

                    result.Add(
                        CreateNonSerializedField(
                            Tree,
                            field,
                            StructureKey
                            + "/field:"
                            + GetFieldStructureName(
                                field)));

                    continue;
                }

                bool isPublic =
                    field.IsPublic;

                bool hasSerializeField =
                    field.IsDefined(
                        typeof(SerializeField),
                        true);

                bool hasSerializeReference =
                    field.IsDefined(
                        typeof(SerializeReference),
                        true);

                // ------------------------------------------------------------
                // Nested objects should include:
                //
                // public fields
                // private [SerializeField]
                // fields using [SerializeReference]
                // ------------------------------------------------------------

                if (!isPublic &&
                    !hasSerializeField &&
                    !hasSerializeReference &&
                    !AbeAttributeUtility.ShowsNonSerializedField(field))
                {
                    continue;
                }

                string structureKey =
                    StructureKey
                    + "/field:"
                    + GetFieldStructureName(
                        field);

                AbeProperty child =
                    CreateNonSerializedField(
                        Tree,
                        field,
                        structureKey);

                result.Add(
                    child);
            }
        }

        // ================================================================
        // Nested Native Properties
        // ================================================================

        private void AddNestedNativeProperties(
            List<AbeProperty> result,
            object target)
        {
            IEnumerable<PropertyInfo> properties =
                AbeReflectionUtility.GetAllProperties(
                    target);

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

                if (!property.CanRead)
                {
                    continue;
                }

                MethodInfo getter =
                    property.GetGetMethod(true);

                if (getter == null)
                {
                    continue;
                }

                if (getter.IsStatic)
                {
                    continue;
                }

                if (!AbeAttributeUtility
                    .HasAbeAttribute(property))
                {
                    continue;
                }

                string structureKey =
                    StructureKey
                    + "/property:"
                    + GetMemberStructureName(
                        property);

                AbeProperty child =
                    CreateNativeProperty(
                        Tree,
                        property,
                        structureKey);

                result.Add(
                    child);
            }
        }

        // ================================================================
        // Nested Methods
        // ================================================================

        private void AddNestedMethods(
            List<AbeProperty> result,
            object target)
        {
            IEnumerable<MethodInfo> methods =
                AbeReflectionUtility.GetAllMethods(
                    target);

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

                string structureKey =
                    StructureKey
                    + "/method:"
                    + GetMethodStructureName(
                        method);

                AbeProperty child =
                    CreateMethod(
                        Tree,
                        method,
                        structureKey);

                result.Add(
                    child);
            }
        }

        // ================================================================
        // Nested Inspection Rules
        // ================================================================

        private static bool CanInspectNestedObject(
            object target)
        {
            if (target == null)
            {
                return false;
            }

            Type type =
                target.GetType();

            if (target is UnityEngine.Object)
            {
                return false;
            }

            if (type.IsPrimitive)
            {
                return false;
            }

            if (type.IsEnum)
            {
                return false;
            }

            if (type == typeof(string))
            {
                return false;
            }

            if (type == typeof(decimal))
            {
                return false;
            }

            if (typeof(Delegate)
                .IsAssignableFrom(type))
            {
                return false;
            }

            if (AbeCollectionUtility
                .IsCollectionType(
                    type))
            {
                return false;
            }

            return true;
        }

        // ================================================================
        // Cycle
        // ================================================================

        /// <summary>
        /// True for a [SerializeReference] value that contains itself further up. Code that
        /// visits all children has to stop here, otherwise it never ends.
        /// </summary>
        internal bool IsCyclicReference =>
            SerializedProperty?.propertyType ==
                SerializedPropertyType.ManagedReference &&
            IsReferenceInParentChain(
                ValueEntry.GetValue());

        private bool IsReferenceInParentChain(
            object target)
        {
            if (target == null)
            {
                return false;
            }

            // The TargetObject of an element is the element itself, which is no cycle.
            if (!IsCollectionElement &&
                ReferenceEquals(
                    TargetObject,
                    target))
            {
                return true;
            }

            for (AbeProperty current = Parent;
                 current != null;
                 current = current.Parent)
            {
                if (current.IsGroup)
                {
                    continue;
                }

                object parentValue =
                    current.ValueEntry.GetValue();

                if (parentValue == null)
                {
                    continue;
                }

                if (ReferenceEquals(
                    parentValue,
                    target))
                {
                    return true;
                }
            }

            return false;
        }

        // ================================================================
        // Structure Key
        // ================================================================

        private static string GetFieldStructureName(
            FieldInfo field)
        {
            string declaringType =
                field.DeclaringType != null
                    ? field.DeclaringType.FullName
                    : string.Empty;

            return declaringType
                   + "."
                   + field.Name;
        }

        private static string GetMemberStructureName(
            PropertyInfo property)
        {
            string declaringType =
                property.DeclaringType != null
                    ? property.DeclaringType.FullName
                    : string.Empty;

            return declaringType
                   + "."
                   + property.Name;
        }

        private static string GetMethodStructureName(
            MethodInfo method)
        {
            string declaringType =
                method.DeclaringType != null
                    ? method.DeclaringType.FullName
                    : string.Empty;

            ParameterInfo[] parameters =
                method.GetParameters();

            string parameterTypes =
                string.Join(
                    ",",
                    parameters
                        .Select(
                            parameter =>
                                parameter.ParameterType.FullName));

            return declaringType
                   + "."
                   + method.Name
                   + "("
                   + parameterTypes
                   + ")";
        }

        // ================================================================
        // Serialized Fallback Type
        // ================================================================

        private static Type GetFallbackSerializedType(
            SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    return typeof(int);

                case SerializedPropertyType.Boolean:
                    return typeof(bool);

                case SerializedPropertyType.Float:
                    return typeof(float);

                case SerializedPropertyType.String:
                    return typeof(string);

                case SerializedPropertyType.ObjectReference:
                    return typeof(UnityEngine.Object);

                case SerializedPropertyType.Vector2:
                    return typeof(Vector2);

                case SerializedPropertyType.Vector3:
                    return typeof(Vector3);

                case SerializedPropertyType.Vector4:
                    return typeof(Vector4);

                case SerializedPropertyType.Vector2Int:
                    return typeof(Vector2Int);

                case SerializedPropertyType.Vector3Int:
                    return typeof(Vector3Int);

                case SerializedPropertyType.Color:
                    return typeof(Color);

                case SerializedPropertyType.Rect:
                    return typeof(Rect);

                case SerializedPropertyType.RectInt:
                    return typeof(RectInt);

                case SerializedPropertyType.Bounds:
                    return typeof(Bounds);

                case SerializedPropertyType.BoundsInt:
                    return typeof(BoundsInt);

                default:
                    return typeof(object);
            }
        }
    }
}