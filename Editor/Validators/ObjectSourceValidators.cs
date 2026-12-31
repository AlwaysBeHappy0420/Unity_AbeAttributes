using UnityEditor;

namespace AbeAttributes.Editor
{
    /// <summary>Reports values that were assigned before the attribute was added.</summary>
    public sealed class AssetsOnlyValidator : AbeValidator<AssetsOnlyAttribute>
    {
        protected override void Validate(AbeProperty property, AssetsOnlyAttribute attribute)
        {
            if (property.GetValue() is UnityEngine.Object value && value != null && !EditorUtility.IsPersistent(value))
                property.State.AddError(property.Name + " must be an asset, not an object from a scene.");
        }
    }

    public sealed class SceneObjectsOnlyValidator : AbeValidator<SceneObjectsOnlyAttribute>
    {
        protected override void Validate(AbeProperty property, SceneObjectsOnlyAttribute attribute)
        {
            if (property.GetValue() is UnityEngine.Object value && value != null && EditorUtility.IsPersistent(value))
                property.State.AddError(property.Name + " must be an object from the scene, not an asset.");
        }
    }
}
