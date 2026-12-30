using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace AbeAttributes.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(UnityEngine.Object), true)]
    public class AbeInspector
        : UnityEditor.Editor
    {
        private AbePropertyTree _propertyTree;

        private bool? _usesAbe;

        // An Inspector that derives from this one chose Abe on purpose, and it may draw more in
        // OnInspectorGUI. Otherwise all selected objects have the same type.
        private bool UsesAbe =>
            _usesAbe ??=
                GetType() != typeof(AbeInspector) ||
                AbeTypeUsage.NeedsAbe(target.GetType());

        protected virtual void OnEnable()
        {
            if (!IsValidTarget()) return;

            if (UsesAbe)
                _propertyTree = new AbePropertyTree(serializedObject);
        }

        protected virtual void OnDisable()
        {
            _propertyTree?.Dispose();
            _propertyTree = null;
        }

        public override VisualElement CreateInspectorGUI()
        {
#if UNITY_2022_2_OR_NEWER
            // Same Inspector that Unity shows without Abe. It has to be the UI Toolkit one,
            // because PropertyDrawers without an IMGUI version only work there.
            if (IsValidTarget() && !UsesAbe)
            {
                VisualElement root = new VisualElement();
                InspectorElement.FillDefaultInspector(root, serializedObject, this);
                return root;
            }
#endif
            return base.CreateInspectorGUI();
        }

        public override void OnInspectorGUI()
        {
            if (!IsValidTarget())
                return;

            if (!UsesAbe)
            {
                DrawDefaultInspector();
                return;
            }

            // 重编译/目标变化后 tree 可能为空或已失效
            if (_propertyTree == null)
                _propertyTree = new AbePropertyTree(serializedObject);

            _propertyTree.BeginDraw();
            _propertyTree.Draw();
            _propertyTree.EndDraw();
        }

        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying &&
                   _propertyTree != null &&
                   _propertyTree.HasLiveValues;
        }

        private bool IsValidTarget()
        {
            if (targets == null || targets.Length == 0) return false;
            foreach (var t in targets)
                if (t == null) return false; // Unity 重载的 == 会检测已销毁对象
            return true;
        }
    }
}
