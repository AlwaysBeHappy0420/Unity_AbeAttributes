using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    public sealed class PathPickerDrawer : AbeAttributeDrawer<PathPickerAttribute>
    {
        private const float ButtonWidth = 24f;

        protected override void DrawAttributePropertyLayout(
            AbeProperty property,
            GUIContent label,
            PathPickerAttribute attribute)
        {
            if (property.IsCollection)
            {
                CallNextDrawer(property, label);
                return;
            }

            if (property.ValueType != typeof(string))
            {
                EditorGUILayout.HelpBox("FilePicker and FolderPicker can be used only on strings.", MessageType.Warning);
                CallNextDrawer(property, label);
                return;
            }

            using (var scope = new AbePropertyScope(property, label))
            using (new EditorGUI.DisabledScope(!property.CanWrite))
            {
                Rect rect = EditorGUILayout.GetControlRect();
                Rect button = new Rect(rect.xMax - ButtonWidth, rect.y, ButtonWidth, rect.height);
                Rect field = new Rect(rect.x, rect.y, rect.width - ButtonWidth - 2f, rect.height);

                HandleDrop(field, property, attribute);

                EditorGUI.BeginChangeCheck();
                string path = EditorGUI.TextField(field, scope.Label, property.GetValue<string>() ?? string.Empty);

                if (EditorGUI.EndChangeCheck())
                    property.SetValue(path.Replace('\\', '/'));

                // The file dialog blocks the editor, which breaks the GUI event that is being
                // drawn. So open it afterwards.
                if (GUI.Button(button, "…", EditorStyles.miniButton))
                    EditorApplication.delayCall += () => OpenDialog(property, attribute);
            }
        }

        private static void HandleDrop(Rect rect, AbeProperty property, PathPickerAttribute attribute)
        {
            Event e = Event.current;

            if (!GUI.enabled ||
                e.type != EventType.DragUpdated && e.type != EventType.DragPerform ||
                !rect.Contains(e.mousePosition) ||
                DragAndDrop.paths == null ||
                DragAndDrop.paths.Length != 1 ||
                !AbePathUtility.Matches(DragAndDrop.paths[0], attribute))
            {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                SetPath(property, attribute, DragAndDrop.paths[0]);
            }

            e.Use();
        }

        private static void OpenDialog(AbeProperty property, PathPickerAttribute attribute)
        {
            string current = AbePathUtility.ToDiskPath(property.GetValue<string>(), attribute.RelativeTo);
            string folder = string.IsNullOrEmpty(current) ? null : Path.GetDirectoryName(current);

            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                folder = string.IsNullOrEmpty(attribute.RelativeTo) ? "Assets" : attribute.RelativeTo;

            string path = attribute is FilePickerAttribute file
                ? EditorUtility.OpenFilePanel("Choose a file", folder, file.Extension ?? string.Empty)
                : EditorUtility.OpenFolderPanel("Choose a folder", folder, string.Empty);

            // Empty after Cancel.
            if (!string.IsNullOrEmpty(path))
                property.Tree.ApplyChange(() => SetPath(property, attribute, path));
        }

        private static void SetPath(AbeProperty property, PathPickerAttribute attribute, string path)
        {
            if (AbePathUtility.TryGetStoredPath(path, attribute.RelativeTo, AbePathUtility.ProjectFolder, out string stored))
            {
                property.SetValue(stored);
                return;
            }

            Debug.LogWarning(
                "'" + path + "' is not inside of '" + attribute.RelativeTo + "', so '" + property.Name + "' was not changed.",
                property.Tree.Target);
        }
    }

    public sealed class PathPickerValidator : AbeValidator<PathPickerAttribute>
    {
        protected override void Validate(AbeProperty property, PathPickerAttribute attribute)
        {
            if (property.IsCollection || property.ValueType != typeof(string))
                return;

            string path = property.GetValue<string>();

            if (string.IsNullOrEmpty(path))
                return;

            string diskPath = AbePathUtility.ToDiskPath(path, attribute.RelativeTo);
            bool exists = attribute is FilePickerAttribute ? File.Exists(diskPath) : Directory.Exists(diskPath);

            if (!exists)
                property.State.AddMessage("'" + diskPath + "' does not exist.", MessageType.Warning);
        }
    }

    internal static class AbePathUtility
    {
        // The current directory of the editor is the project folder, so paths that start with
        // "Assets/" can be used as they are.
        public static string ProjectFolder => Directory.GetCurrentDirectory();

        /// <summary>Converts a path from a dialog or a drag to the one that is saved.</summary>
        /// <returns>False when the path is outside of the required folder.</returns>
        public static bool TryGetStoredPath(string path, string relativeTo, string projectFolder, out string stored)
        {
            stored = RemoveFolder(Normalize(path), Normalize(projectFolder));

            if (string.IsNullOrEmpty(relativeTo))
                return true;

            string folder = Normalize(relativeTo);
            string relative = RemoveFolder(stored, folder);

            if (relative == stored)
                return false;

            stored = relative;
            return true;
        }

        public static string ToDiskPath(string stored, string relativeTo)
        {
            return string.IsNullOrEmpty(relativeTo) || string.IsNullOrEmpty(stored) || Path.IsPathRooted(stored)
                ? stored
                : Normalize(relativeTo) + "/" + stored;
        }

        public static bool Matches(string path, PathPickerAttribute attribute)
        {
            if (!(attribute is FilePickerAttribute file))
                return Directory.Exists(path);

            return File.Exists(path) &&
                   (string.IsNullOrEmpty(file.Extension) ||
                    path.EndsWith("." + file.Extension, StringComparison.OrdinalIgnoreCase));
        }

        private static string Normalize(string path)
        {
            return path.Replace('\\', '/').TrimEnd('/');
        }

        private static string RemoveFolder(string path, string folder)
        {
            return path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)
                ? path.Substring(folder.Length + 1)
                : path;
        }
    }
}
