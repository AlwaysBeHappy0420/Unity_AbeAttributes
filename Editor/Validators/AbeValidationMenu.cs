using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbeAttributes.Editor
{
    /// <summary>Runs all validators at once and writes the problems to the Console.</summary>
    internal static class AbeValidationMenu
    {
        private const string Menu = "Tools/AbeAttributes/";

        [MenuItem(Menu + "Validate Open Scenes")]
        private static void ValidateOpenScenes()
        {
            List<MonoBehaviour> components = new List<MonoBehaviour>();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);

                if (!scene.isLoaded)
                    continue;

                foreach (GameObject root in scene.GetRootGameObjects())
                    components.AddRange(root.GetComponentsInChildren<MonoBehaviour>(true));
            }

            Report("open scenes", components.Sum(Validate));
        }

        [MenuItem(Menu + "Validate Prefabs and ScriptableObjects")]
        private static void ValidateAssets()
        {
            string[] paths = AssetDatabase.FindAssets("t:Prefab t:ScriptableObject", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .ToArray();

            int problems = 0;

            try
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar(
                            "AbeAttributes",
                            paths[i],
                            (float)i / paths.Length))
                    {
                        break;
                    }

                    problems += ValidateAsset(paths[i]);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Report(paths.Length + " assets", problems);
        }

        private static int ValidateAsset(string path)
        {
            UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);

            return asset is GameObject prefab
                ? prefab.GetComponentsInChildren<MonoBehaviour>(true).Sum(Validate)
                : Validate(asset);
        }

        private static int Validate(UnityEngine.Object target)
        {
            // A component whose script is missing is null.
            if (target == null)
                return 0;

            List<AbeValidationIssue> issues = AbeValidation.Validate(target);

            foreach (AbeValidationIssue issue in issues)
            {
                string text = "[" + target.GetType().Name + "] " + target.name + ": " + issue;

                if (issue.Message.Type == MessageType.Error)
                    Debug.LogError(text, target);
                else
                    Debug.LogWarning(text, target);
            }

            return issues.Count;
        }

        private static void Report(string what, int problems)
        {
            Debug.Log("AbeAttributes checked " + what + ": " + (problems == 0 ? "no problems." : problems + " problems."));
        }
    }
}
