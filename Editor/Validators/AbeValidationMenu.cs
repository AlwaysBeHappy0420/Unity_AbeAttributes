using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbeAttributes.Editor
{
    /// <summary>Checks or fills many objects at once and writes the result to the Console.</summary>
    internal static class AbeValidationMenu
    {
        private const string Menu = "Tools/AbeAttributes/";

        [MenuItem(Menu + "Validate Open Scenes")]
        private static void ValidateOpenScenes()
        {
            Report("open scenes", GetSceneComponents().Sum(Validate));
        }

        private static List<MonoBehaviour> GetSceneComponents()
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

            return components;
        }

        [MenuItem(Menu + "Validate Prefabs and ScriptableObjects")]
        private static void ValidateAssets()
        {
            int problems = VisitAssets("t:Prefab t:ScriptableObject", ValidateAsset, out int count);
            Report(count + " assets", problems);
        }

        // AutoGet fills a field when its object is shown in the Inspector. These fill the rest.
        [MenuItem(Menu + "Fill AutoGet in Open Scenes")]
        private static void FillScenes()
        {
            int filled = GetSceneComponents().Sum(component => AbeAutoGet.FillAll(component, true));
            Debug.Log("AbeAttributes filled " + filled + " AutoGet fields in the open scenes.");
        }

        [MenuItem(Menu + "Fill AutoGet in Prefabs")]
        private static void FillPrefabs()
        {
            int filled = VisitAssets("t:Prefab", FillPrefab, out _);

            if (filled > 0)
                AssetDatabase.SaveAssets();

            Debug.Log("AbeAttributes filled " + filled + " AutoGet fields in prefabs.");
        }

        private static int FillPrefab(string path)
        {
            // Imported models are listed as prefabs too, but cannot be changed.
            return AssetDatabase.LoadMainAssetAtPath(path) is GameObject prefab &&
                   PrefabUtility.GetPrefabAssetType(prefab) != PrefabAssetType.Model
                ? prefab.GetComponentsInChildren<MonoBehaviour>(true)
                    .Sum(component => AbeAutoGet.FillAll(component, true))
                : 0;
        }

        /// <summary>Visits all matching assets with a progress bar and adds up the results.</summary>
        private static int VisitAssets(string filter, System.Func<string, int> visit, out int count)
        {
            string[] paths = AssetDatabase.FindAssets(filter, new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .ToArray();

            int result = 0;
            count = paths.Length;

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

                    result += visit(paths[i]);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return result;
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
