# Changelog

## 0.5.0

### Changed

- Lists look and behave like the ones of Unity. They use the same styles and sizes, other elements move aside while you drag, and rows can be dragged anywhere.
- Lists support several selected elements with Ctrl and Shift, and the arrow keys, Delete and Escape.
- `FoldoutGroup`, `TabGroup`, `GroupStart`, `EnumToggleButtons`, `SubclassSelector` and long `Dropdown` lists use Unity's own styles.
- `ProgressBar` is Unity's progress bar. Colors other than blue keep their color.
- `TableMatrix` draws normal toggles. `DrawElementMethod` still draws whatever you like.

### Added

- `AbeEditorGUI.FoldoutHeader` for your own drawers.

## 0.4.0

### Added

- `AutoGet` fills empty component fields from the same object, its children, its parents or the scene. **Tools > AbeAttributes > Fill AutoGet** does this for whole scenes and all prefabs.
- `EnumToggleButtons` draws an enum as a row of buttons and supports `[Flags]`.
- `FilePicker` and `FolderPicker` choose a path, with a warning when it does not exist.

### Fixed

- `ShowIf`, `EnableIf` and the other conditions check every selected object, not only the first one.
- All foldouts inside of a list element move along with it, also those of `InlineEditor`.
- Validating objects with `[SerializeReference]` fields that reference each other no longer hangs.

### Changed

- The demo shows the features of 0.3.0 and 0.4.0.

## 0.3.1

### Fixed

- Foldout arrows stay inside of tabs, box groups, table cells and horizontal groups.
- The header of a `FoldoutGroup` and long list names are no longer cut off at the label width.
- Parameter names of a `Button` are readable, for example "Max Count" instead of "maxCount".

### Added

- `AbeBoxScope` draws a box with the arrows inside, for your own drawers.

## 0.3.0

### Added

- `AssetSelector` finds assets by name, folder or the value of a field.
- `AssetsOnly` and `SceneObjectsOnly`.
- `SubclassSelector` picks the class of a `[SerializeReference]` field.
- `InlineEditor` shows the Inspector of a referenced object.
- `TabGroup` and `TableList`.
- `Scene`, `Tag`, `Layer`, `SortingLayer` and `AnimatorParam`.
- `Dropdown` has a search box when there are more than 15 options.
- Lists: click a handle to select an element, `-` removes it. Pages for more than 100 elements.
- **Tools > AbeAttributes** validates the open scenes, or all prefabs and ScriptableObjects.
- `AbeSearchDropdown` and `AbePropertyTree.ApplyChange` for your own drawers.

### Changed

- A new element of a `[SerializeReference]` list starts empty. It used to share the object of the last element.

## 0.2.0

### Fixed

- Attributes on and inside of serialized lists work again, for example `[Dropdown] List<string>` or `[ShowIf]` in a list element.
- `[Button]` and other attributed members inside of list elements are shown.
- Open list elements stay open when they are moved.
- `Dropdown` works with `DropdownList<T>` and no longer shows the first option when the current value is not in the list.
- A wrong name in `ShowIf`, `HideIf`, `EnableIf` or `DisableIf` shows an error instead of hiding the field.
- Conditions inside of structs update immediately.
- `GroupStart` uses the style that was passed to it.
- `[Header]`, `[Space]`, `[Tooltip]`, prefab overrides and the right-click menu work with `Dropdown`, `EnumFlags`, `FlexibleRange`, `MinMaxSlider` and `ProgressBar`.
- `MinValue` and `MaxValue` only write a value when it changes, and find dynamic limits in nested classes.
- `long`, `uint`, `ulong` and `double` keep their precision.
- Compiles on Unity versions without `EntityId`.

### Added

- `Button`, `ShowInInspector`, `InfoBox`, `PropertyOrder` and `FoldoutGroup`.
- `OnValueChanged` is implemented.
- `SerializableMatrix<T>`, so `TableMatrix` can save its data.
- Extension points: `AbeValidator<TAttribute>`, `AbeGroupAttribute`, `AbePropertyScope`, `AbeValueFieldRegistry.Register`, and `GetValue`, `SetValue` and `ValueType` on `AbeProperty`.
- `AbeValidation.Validate` runs the validators without an Inspector.
- Package files, assembly definitions, tests and a demo.

### Changed

- Lists that use Abe have a new look that matches Unity's own lists, with drag handles. An element is named after its first string or enum.
- Conditions such as `ShowIf` also look for their member on the objects around the property, for example on the owner of a list.
- Types that do not use Abe get the normal Unity Inspector.
- Public fields that Unity does not serialize are only shown with an Abe attribute, such as `[ShowInInspector]`.
- `PopToConsole` only traces in the editor and in development builds. Define `ABE_POP_TO_CONSOLE_IN_RELEASE` to include release builds.
- `[Required]` treats an empty string as missing.
- Foldouts are remembered until the editor closes and no longer written to `EditorPrefs`.
- Custom validators derive from `AbeValidator<TAttribute>` instead of `AbePropertyValidator`.
