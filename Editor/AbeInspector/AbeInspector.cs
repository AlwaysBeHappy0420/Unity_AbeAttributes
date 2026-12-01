using UnityEditor;

namespace AbeAttributes.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(UnityEngine.Object), true)]
    public class AbeInspector
        : UnityEditor.Editor
    {
        private AbePropertyTree _propertyTree;

        protected virtual void OnEnable()
        {
            if (!IsValidTarget()) return;
            _propertyTree = new AbePropertyTree(serializedObject);
        }

        protected virtual void OnDisable()
        {
            _propertyTree?.Dispose();
            _propertyTree = null;
        }

        public override void OnInspectorGUI()
        {
            if (!IsValidTarget())
                return;

            // 重编译/目标变化后 tree 可能为空或已失效
            if (_propertyTree == null)
                _propertyTree = new AbePropertyTree(serializedObject);

            _propertyTree.BeginDraw();
            _propertyTree.Draw();
            _propertyTree.EndDraw();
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
