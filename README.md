# AbeAttributes

A lightweight, extensible Inspector framework for Unity.

AbeAttributes builds its own **Property Model** and processes properties through a modular Editor pipeline.

The goal is simple:

> Make Inspector features easy to extend without turning the Inspector into a monolithic system.

The repository also contains **PopToConsole**, a separate runtime debugging tool for observing method calls and value access/mutation during gameplay.

> **Status:** Actively developed. APIs and internal architecture may change.

---

## Features

### Inspector Framework

* Custom `AbeInspector` entry point
* `AbePropertyTree` / `AbeProperty` property model
* Reflection-based member discovery
* Unified value access through `AbeValueEntry`
* Serialized and reflection-based value access
* Nested object inspection
* Collection and collection-element inspection
* Collection element properties
* Method invocation support
* Extensible property processors
* Property state updaters
* Validation
* Extensible drawer chain
* Custom Inspector rendering

### Built-in Attributes

| Use | Attributes |
| --- | --- |
| Drawing | `Dropdown`, `EnumToggleButtons`, `EnumFlags`, `FlexibleRange`, `MinMaxSlider`, `ProgressBar`, `ShowAssetPreview`, `TableMatrix`, `TableList` |
| References | `AutoGet`, `AssetSelector`, `AssetsOnly`, `SceneObjectsOnly`, `InlineEditor`, `SubclassSelector` |
| Names and paths | `Scene`, `Tag`, `Layer`, `SortingLayer`, `AnimatorParam`, `FilePicker`, `FolderPicker` |
| Validation | `Required`, `MinValue`, `MaxValue`, `ValidateInput` |
| Conditions | `ShowIf`, `HideIf`, `EnableIf`, `DisableIf`, `ReadOnly`, `HideIn` |
| Layout | `GroupStart`, `FoldoutGroup`, `TabGroup`, `GroupEnd`, `PropertyOrder`, `PropertySpace`, `LabelText`, `HideLabel`, `InfoBox` |
| Behavior | `Button`, `ShowInInspector`, `OnValueChanged` |

Attributes are intentionally kept lightweight.

From the user's perspective, an Attribute is simply metadata describing intent.

Internally, that Attribute may be consumed by a:

* Processor
* State Updater
* Validator
* Drawer
* Or multiple systems

---

# Quick Start

```csharp
using UnityEngine;
using AbeAttributes;

public class CharacterData : MonoBehaviour
{
    [ProgressBar(100f)]
    [OnValueChanged(nameof(OnHealthChanged))]
    public float Health = 75f;

    [MinValue(0)]
    public int Level = 1;

    [Required]
    public GameObject Target;

    [ValidateInput(nameof(IsValid))]
    public string Name;

    private bool IsValid(string value)
    {
        return !string.IsNullOrWhiteSpace(value);
    }

    private void OnHealthChanged(float value)
    {
        Debug.Log("Health is now " + value);
    }

    [Button]
    private void Heal()
    {
        Health = 100f;
    }
}
```

AbeAttributes reads the metadata from these Attributes and applies the corresponding Editor-side behavior to each property.

---

# Examples

## Dropdown

A basic Dropdown can use a method or member as its value source.

```csharp
[Dropdown(nameof(GetWeapons))]
public int SelectedWeapon;

private DropdownList<int> GetWeapons()
{
    var list = new DropdownList<int>();

    list.Add("Sword", 0);
    list.Add("Bow", 1);
    list.Add("Staff", 2);

    return list;
}
```

The selected value is written back through `AbeValueEntry`.

---

## Dropdown on Collections

Dropdown also works with collection elements.

```csharp
private List<string> labelList = new();

[Dropdown(nameof(labelList))]
[SerializeField]
private List<string> labels = new();
```

A collection is represented as a parent property with individual element properties:

```text
labels
├── Element 0
├── Element 1
├── Element 2
└── ...
```

Each element is represented by its own `AbeProperty` and `AbeValueEntry`.

The element uses its actual element type:

```text
List<string>
    ↓
Element 0 → string
Element 1 → string
Element 2 → string
```

Selecting a value therefore writes directly to the corresponding collection element:

```csharp
labels[index] = selectedValue;
```

The same property model is used for both native and serialized collections.

### Collection Attributes

Collection-level Attributes remain attached to the collection property itself.

For example:

```csharp
[ShowIf(nameof(isLoveInterest))]
[SerializeField]
private List<ReplySection> replies;
```

is represented conceptually as:

```text
replies
└── ShowIf(isLoveInterest)

    Element 0
    Element 1
    Element 2
```

Collection elements are independent `AbeProperty` instances and do not blindly inherit the Attributes of the parent collection field.

This is important because the element's `TargetObject` may be a different object type from the collection owner.

For example:

```text
Tweet
└── replies
      ↓
   ReplySection
```

A condition defined for `Tweet` should not automatically be evaluated against `ReplySection`.

When several objects are selected, a condition has to be true for all of them.

---

## Buttons and Order

`[Button]` turns a method into a button. Parameters become editable fields.

```csharp
[Button("Heal", Height = 26f, Mode = ButtonMode.PlayMode)]
private void Heal(float amount) { ... }
```

Methods are drawn after all fields. Use `PropertyOrder` to move them, either with a number or behind another member. A member that follows one inside of a group joins that group.

```csharp
[Button, PropertyOrder(nameof(Health))]
private void Heal() { ... }
```

---

## Groups

A group starts at the member with the group attribute and ends at the member with `[GroupEnd]`.

```csharp
[GroupStart("Stats", GroupStyle.Horizontal)]
public int Health;

[GroupEnd]
public int Mana;

[FoldoutGroup("Advanced"), GroupEnd]
public float Secret;
```

A `TabGroup` ends where the next one starts. `[GroupEnd]` closes the whole tab bar.

```csharp
[TabGroup("Combat")]
public int Attack;
public int Defense;

[TabGroup("Look")]
public Color Color;

[GroupEnd]
public Material Material;
```

---

## Finding Components

`[AutoGet]` fills an empty component field, array or list, so that you do not have to drag the reference. It never replaces a value.

```csharp
[AutoGet]
public Rigidbody Body;

[AutoGet(AutoGetSource.Children)]
public List<Renderer> Renderers;

[AutoGet(AutoGetSource.Scene)]
public Camera Camera;
```

Fields are filled when the object is shown in the Inspector, and nothing is searched at runtime. **After you add the attribute to an existing script, run Tools > AbeAttributes > Fill AutoGet once.** Otherwise the field stays empty on objects that nobody opened.

---

## Finding Assets

`[AssetSelector]` adds a searchable list of matching assets next to an object field. All conditions are optional and are combined.

```csharp
// The name contains "Enemy". Supports the syntax of the Project window, such as "l:Boss".
[AssetSelector("Enemy", Folder = "Assets/Prefabs")]
public GameObject Prefab;

// Only items whose field "type" is Weapon.
[AssetSelector(Field = "type", Value = ItemType.Weapon)]
public ItemData Weapon;

// "$" reads the value from a member of this object.
public ItemType CurrentType;

[AssetSelector(Field = "type", Value = "$" + nameof(CurrentType))]
public ItemData Item;
```

For prefabs, `Field` is looked up on every component of the root object. A search with `Field` has to load the assets that it checks, so add a `Folder` in large projects.

`[AssetsOnly]` and `[SceneObjectsOnly]` only check where an object comes from. `[InlineEditor]` adds a foldout with the Inspector of the referenced object.

---

## Files and Folders

`[FilePicker]` and `[FolderPicker]` add a button to a string. Files can also be dragged onto the field.

```csharp
[FilePicker("json", RelativeTo = "Assets/StreamingAssets")]
public string LevelFile;
```

Paths that start with `Assets/` do not exist in a build. For files that are read at runtime, use `RelativeTo` and combine the value with `Application.streamingAssetsPath`.

---

## Choosing a Class

`[SubclassSelector]` picks the class of a `[SerializeReference]` field. The classes need `[Serializable]` and a constructor without parameters.

```csharp
[SerializeReference, SubclassSelector]
public List<IEffect> Effects;
```

---

## Lists

Lists work like the ones of Unity: drag a row to move it, select several with Ctrl or Shift, and remove them with `-` or Delete. An element is named after its first string or enum. Lists with more than 100 elements are split into pages. `[TableList]` draws one row per element.

---

## Values That Unity Does Not Serialize

Properties, private fields and types such as `Dictionary` are shown with `[ShowInInspector]`. This only displays them, they are not saved.

```csharp
[ShowInInspector]
public float HealthPercent => Health / MaxHealth * 100f;
```

Unity does not save `bool[,]` either. Use `SerializableMatrix<bool>` for a grid that keeps its values:

```csharp
[TableMatrix]
public SerializableMatrix<bool> Shape = new SerializableMatrix<bool>(4, 3);
```

---

# Unity Addressables

AbeAttributes treats Unity Addressables `AssetReference` types as terminal values.

For example:

```csharp
using UnityEngine.AddressableAssets;

public class FloorFurniture : Furniture
{
    public AssetReferenceT<FurnitureTag> FrontLeft;
    public AssetReferenceT<FurnitureTag> FrontRight;
    public AssetReferenceT<FurnitureTag> BackLeft;
    public AssetReferenceT<FurnitureTag> BackRight;
}
```

`AssetReferenceT<T>` will be displayed as a value instead of being recursively expanded into Addressables' internal serialized fields.

Conceptually:

```text
FrontLeft
    AssetReferenceT<FurnitureTag>
          ↓
      Terminal Value
```

rather than:

```text
FrontLeft
├── Addressable internal field
├── GUID
├── Sub-object information
└── Other internal serialized data
```

This keeps third-party Unity types from unintentionally becoming part of the nested property tree.

---

# Architecture

AbeAttributes is centered around a custom property model.

```text
Unity Inspector
      │
      ▼
AbeInspector
      │
      ▼
AbePropertyTree
      │
      ▼
AbeProperty
      │
      ├── Member Information
      ├── Attributes
      ├── ValueEntry
      ├── State
      ├── Context
      └── Children
            │
            ▼
      Property Processing
            │
            ├── Processors
            ├── State Updaters
            └── Validators
            │
            ▼
      Drawer Resolution
            │
            ▼
        Drawer Chain
            │
            ▼
       Unity Editor GUI
```

The important idea is that the Inspector does not need to know how every Attribute works.

The property model provides a common representation that the rest of the framework can consume.

---

# AbeInspector

`AbeInspector` is the Unity Inspector entry point.

Its responsibility is to connect Unity's Inspector lifecycle to the AbeAttributes property system.

Individual Attributes and their behaviors remain outside the Inspector itself.

Types that do not use Abe, neither directly nor in a nested type, get the normal Unity Inspector. No property tree is built for them.

---

# AbePropertyTree

`AbePropertyTree` manages the property hierarchy for an inspected object.

A property tree can contain:

```text
Property
├── Child
├── Child
└── Child
    ├── Child
    └── Child
```

Nested objects and collections are represented as child `AbeProperty` instances.

This means the same property systems can operate on:

* Normal fields
* Properties
* Nested objects
* Serialized properties
* Collection elements
* Methods

---

# AbeProperty

`AbeProperty` is the central property model.

It brings together:

* Member metadata
* Attributes
* Value access
* Property state
* Context
* Parent/child relationships
* Collection information

A property can therefore represent more than just a field.

For example:

```text
AbeProperty
├── Normal Field
├── Serialized Property
├── Native Property
├── Method
├── Collection Element Property
└── Group
```

The goal is to keep property information centralized instead of repeatedly resolving reflection and serialization information in every subsystem.

Collection elements are also represented as independent `AbeProperty` instances, allowing the rest of the property pipeline to work with elements without requiring separate systems for every collection type.

---

# AbeValueEntry

`AbeValueEntry` provides a common interface for reading and writing values.

```text
AbeProperty
      │
      ▼
AbeValueEntry
├── GetValue()
├── GetValues()
├── SetValue(...)
├── Collection Access
└── Method Invocation
```

The rest of the framework does not need to know whether a value came from:

* Unity serialization
* Reflection
* A collection element
* A nested property
* A method

The appropriate accessor handles that internally.

---

# Collection Value Model

Collections are represented as properties with child properties.

For:

```csharp
List<int> Values;
```

the property tree can be:

```text
Values
├── Element 0
├── Element 1
└── Element 2
```

Each element has its own `AbeProperty` and `AbeValueEntry`.

The element's value type is the actual element type:

```text
List<int>
    ↓
Element
    ↓
int
```

rather than:

```text
Element
    ↓
List<int>
```

This is important because element-level behavior should operate on the element itself.

For example:

```csharp
[Dropdown(nameof(Options))]
public List<string> Values;
```

creates individual string elements that can be edited through the same property model.

When an element changes, the existing value access system resolves the collection and writes the value back to its index.

---

# Property Pipeline

Processors, State Updaters, Validators, and Drawers remain separate internal responsibilities.

The public-facing concept is simply an Attribute.

```text
Attribute
    │
    ▼
AbeProperty
    │
    ├── Processor
    ├── State Updater
    ├── Validator
    └── Drawer
```

The Attribute describes what a property should do, while the Editor pipeline consumes that metadata.

A feature may use one system or several depending on what it needs to do.

---

## Processors

Processors operate on the property model itself.

They are useful when a feature needs to modify or prepare property information before drawing.

The project currently contains processor systems such as:

```text
Property Processor
Validator Processor
Group Processor
```

---

## State Updaters

State Updaters convert Attribute or condition information into `AbePropertyState`.

For example, a state-related feature can conceptually work like:

```text
Attribute / Condition
        │
        ▼
   State Updater
        │
        ▼
AbePropertyState
        │
        ▼
      Drawer
```

The drawer does not need to know why a property became disabled, hidden, or otherwise modified.

---

## Validators

Validators check whether a property's current value satisfies a rule.

Examples:

```text
Required
MinValue
MaxValue
ValidateInput
```

Validation is deliberately kept separate from rendering.

```text
AbeProperty
     ↓
 Validator
     ↓
Validation Result
     ↓
Inspector Feedback
```

---

# Drawers

Drawers are responsible for Inspector rendering.

AbeAttributes uses an extensible drawer chain.

```text
AbeProperty
     │
     ▼
 Drawer 1
     │
     ▼
 Drawer 2
     │
     ▼
 Drawer 3
     │
     ▼
Default Drawer
```

This allows multiple systems to participate in drawing the same property.

For example, a collection property with a Dropdown Attribute can be handled conceptually as:

```text
Dropdown Drawer
      │
      └── collection detected
              │
              ▼
        next drawer
              │
              ▼
       Collection Drawer
              │
              ▼
        Element 0
        Element 1
        Element 2
              │
              └── each element is processed as its own AbeProperty
```

This keeps collection rendering and element rendering separate.

---

# Adding a New Attribute

A new feature normally starts with a lightweight Attribute that stores configuration.

```csharp
using System;

namespace AbeAttributes
{
    [AttributeUsage(
        AttributeTargets.Field |
        AttributeTargets.Property |
        AttributeTargets.Method)]
    public sealed class MyFeatureAttribute : AbeAttribute
    {
        public int Value { get; }

        public MyFeatureAttribute(int value)
        {
            Value = value;
        }
    }
}
```

Then decide which Editor-side system should consume it.

All of these classes are found automatically. They can live in any Editor assembly that references `AbeAttributes.Editor`.

### Drawer

Use a Drawer when the feature changes how the property is rendered.

```csharp
public sealed class MyFeatureDrawer : AbeAttributeDrawer<MyFeatureAttribute>
{
    protected override void DrawAttributePropertyLayout(
        AbeProperty property, GUIContent label, MyFeatureAttribute attribute)
    {
        // Adds [Header], [Tooltip], prefab overrides and the right-click menu.
        using (var scope = new AbePropertyScope(property, label))
        {
            EditorGUI.BeginChangeCheck();
            int value = EditorGUILayout.IntField(scope.Label, property.GetValue<int>());

            if (EditorGUI.EndChangeCheck())
                property.SetValue(value);
        }
    }
}
```

Derive from `AbeValueDrawer<T>` to draw a type without an attribute. Use `property.Tree.Defer(...)` for actions that add or remove properties.

### Validator

Use a Validator when the feature checks the current value or configuration.

```csharp
public sealed class MyFeatureValidator : AbeValidator<MyFeatureAttribute>
{
    protected override void Validate(AbeProperty property, MyFeatureAttribute attribute)
    {
        if (property.GetValue<int>() > attribute.Value)
            property.State.AddError("Too large");
    }
}
```

Validators do not draw anything, so they also run without an Inspector. `AbeValidation.Validate(target)` returns all issues of an object, for example for a build check. **Tools > AbeAttributes** checks the open scenes or all prefabs and ScriptableObjects.

### Group

Derive the Attribute from `AbeGroupAttribute` and draw it with an `AbeGroupDrawer<T>`. `DrawChildren` draws the members.

### State Updater

Use a State Updater when the feature changes property state such as enabled/disabled or visibility.

### Processor

Use a Processor when the feature needs to modify or prepare the property model itself.

### Combination

Some features legitimately require multiple systems.

The Attribute remains a lightweight description of intent; the Editor implementation owns the behavior.

---

# PopToConsole

PopToConsole is a separate runtime debugging feature included in the repository.

Instead of relying on repeated `Debug.Log` calls, it instruments compiled members so that selected runtime behavior can be observed during gameplay.

Conceptually:

```text
[PopToConsole]
       │
       ▼
Instrumentation
       │
       ▼
Instrumented Method / Accessor
       │
       ▼
PopToConsoleRuntime
       │
       ▼
Unity Console
```

The goal is to answer questions such as:

> When was this method called?

> When was this value accessed?

> When was this value changed?

This complements a traditional step debugger rather than trying to replace it.

Only the editor and development builds are instrumented. Add `ABE_POP_TO_CONSOLE_IN_RELEASE` to the scripting define symbols to include release builds.

---

# Project Structure

The repository is broadly divided into public/runtime-facing definitions and Editor implementation.

A simplified structure is:

```text
Core/
├── Attributes/
├── PopToConsole/
│   ├── Runtime/
│   └── Editor/
└── Shared Types/

Editor/
├── AbeInspector/
│   ├── Property Tree
│   ├── AbeProperty
│   ├── Value Access
│   ├── Drawers
│   └── Processing
└── Other Editor Systems
```

The exact folder organization may continue to evolve while the architecture is refined.

The important separation is between:

```text
Attribute / Runtime Definition
            │
            ▼
       Editor Pipeline
```

rather than putting Inspector behavior directly into the Attribute definition.

---

# Installation

Requires Unity 2021.3 or newer.

### Package Manager

1. Open **Window > Package Manager**.
2. Choose **+ > Add package from git URL**.
3. Enter `https://github.com/AlwaysBeHappy0420/Unity_AbeAttributes.git`.

The **Samples** tab of the package has a demo component that uses most attributes.

### Source

Copy the repository into the `Assets` folder of your project, for example to `Assets/AbeAttributes/`.

Scripts in your own assembly definitions need a reference to `AbeAttributes`. Scripts without one can use it directly.

---

# Design Goals

### Custom Property Model

Keep property information centralized and reusable.

### Modular Pipeline

Keep processing, state, validation, value access, and drawing responsibilities separate.

### Lightweight Attributes

Attributes describe intent instead of implementing the entire feature.

### Extensibility

New features should be addable without turning the Inspector into a large collection of special cases.

### Unified Property Handling

Nested objects, collections, serialized values, reflection values, and methods should be represented through the same property model wherever practical.

### Unity Integration

Unity-specific types such as Addressables references should integrate cleanly without exposing irrelevant internal implementation details.

### Runtime Debugging

PopToConsole addresses runtime behavior tracing, which is a different problem from Inspector presentation.

---

# What AbeAttributes Is

AbeAttributes is an Editor framework built on top of Unity's existing serialization and reflection systems.

It does not attempt to replace Unity's serialization system.

Instead, it provides a property model and Editor pipeline that allow different systems to operate on a common representation of a property.

This makes it possible to extend Inspector behavior without placing every feature directly inside the Inspector implementation.

---

# Status

AbeAttributes is an actively developed open-source project.

The architecture is still evolving, and APIs or internal implementation details may change.

The current focus is on keeping the framework:

* Modular
* Lightweight
* Extensible
* Easy to understand
* Practical for real Unity projects

Expect changes to APIs, folder organization, and implementation details as the project continues to evolve.

---

# License

[MIT License](LICENSE.md).
