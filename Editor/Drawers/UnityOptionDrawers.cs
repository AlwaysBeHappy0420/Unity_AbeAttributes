using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>
    /// Base of the drawers for names that Unity manages, such as tags and scenes. A string
    /// stores the name, an int stores the number that Unity uses for it.
    /// </summary>
    internal abstract class AbeUnityOptionDrawer<TAttribute> : AbeAttributeDrawer<TAttribute>
        where TAttribute : AbeAttribute
    {
        protected sealed override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            TAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            bool isName = property.ValueType == typeof(string);

            if (!isName && property.ValueType != typeof(int))
            {
                DrawError(property, label, "Use it on a string or int field.", MessageType.Warning);
                return;
            }

            DropdownList<object> list = new DropdownList<object>();
            string error = FillOptions(property, attribute, isName, list);

            if (error != null)
            {
                DrawError(property, label, error, MessageType.Error);
                return;
            }

            AbeDropdownOptions options = AbeDropdownOptions.Create(list);
            object value = property.GetValue();

            // For example a scene that was removed from the Build Settings.
            if (!property.HasMixedValue && IsSet(value) && options.IndexOf(value) < 0)
                EditorGUILayout.HelpBox("'" + value + "' does not exist anymore.", MessageType.Warning);

            AbeOptionField.Draw(property, label, options);
        }

        /// <summary>Adds the options, or returns why there are none.</summary>
        protected abstract string FillOptions(
            AbeProperty property,
            TAttribute attribute,
            bool isName,
            DropdownList<object> options);

        private void DrawError(AbeProperty property, GUIContent label, string message, MessageType type)
        {
            string name = typeof(TAttribute).Name.Replace("Attribute", string.Empty);
            EditorGUILayout.HelpBox(name + ": " + message, type);
            CallNextDrawer(property, label);
        }

        private static bool IsSet(object value)
        {
            return value is string text ? text.Length > 0 : value is int number && number != 0;
        }
    }

    internal sealed class SceneDrawer : AbeUnityOptionDrawer<SceneAttribute>
    {
        protected override string FillOptions(
            AbeProperty property,
            SceneAttribute attribute,
            bool isName,
            DropdownList<object> options)
        {
            // Unity only counts enabled scenes for the build index.
            string[] names = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => System.IO.Path.GetFileNameWithoutExtension(scene.path))
                .ToArray();

            for (int i = 0; i < names.Length; i++)
                options.Add(names[i], isName ? (object)names[i] : i);

            return names.Length == 0 ? "The Build Settings contain no scenes." : null;
        }
    }

    internal sealed class TagDrawer : AbeUnityOptionDrawer<TagAttribute>
    {
        protected override string FillOptions(
            AbeProperty property,
            TagAttribute attribute,
            bool isName,
            DropdownList<object> options)
        {
            if (!isName)
                return "Tags have no number. Use it on a string field.";

            foreach (string tag in InternalEditorUtility.tags)
                options.Add(tag, tag);

            return null;
        }
    }

    internal sealed class LayerDrawer : AbeUnityOptionDrawer<LayerAttribute>
    {
        protected override string FillOptions(
            AbeProperty property,
            LayerAttribute attribute,
            bool isName,
            DropdownList<object> options)
        {
            foreach (string layer in InternalEditorUtility.layers)
                options.Add(layer, isName ? (object)layer : LayerMask.NameToLayer(layer));

            return null;
        }
    }

    internal sealed class SortingLayerDrawer : AbeUnityOptionDrawer<SortingLayerAttribute>
    {
        protected override string FillOptions(
            AbeProperty property,
            SortingLayerAttribute attribute,
            bool isName,
            DropdownList<object> options)
        {
            foreach (SortingLayer layer in SortingLayer.layers)
                options.Add(layer.name, isName ? (object)layer.name : layer.id);

            return null;
        }
    }

    internal sealed class AnimatorParamDrawer : AbeUnityOptionDrawer<AnimatorParamAttribute>
    {
        protected override string FillOptions(
            AbeProperty property,
            AnimatorParamAttribute attribute,
            bool isName,
            DropdownList<object> options)
        {
#if ABE_HAS_ANIMATION
            if (!AbeMemberResolver.TryReadUpwards(property, attribute.AnimatorName, out object source, out string error))
                return error;

            RuntimeAnimatorController runtimeController = source is Animator animator && animator != null
                ? animator.runtimeAnimatorController
                : source as RuntimeAnimatorController;

            // An override controller has the parameters of the controller below it.
            while (runtimeController is AnimatorOverrideController overrideController)
                runtimeController = overrideController.runtimeAnimatorController;

            UnityEditor.Animations.AnimatorController controller =
                runtimeController as UnityEditor.Animations.AnimatorController;

            if (controller == null)
                return "'" + attribute.AnimatorName + "' has no Animator Controller.";

            foreach (UnityEngine.AnimatorControllerParameter parameter in controller.parameters)
                options.Add(parameter.name, isName ? (object)parameter.name : parameter.nameHash);

            return null;
#else
            return "The Animation module is disabled in the Package Manager.";
#endif
        }
    }
}
