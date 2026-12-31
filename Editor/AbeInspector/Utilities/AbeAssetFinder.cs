using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AbeAttributes.Editor
{
    /// <summary>Finds the assets for AssetSelector.</summary>
    internal static class AbeAssetFinder
    {
        public readonly struct Result
        {
            /// <summary>Path without extension, relative to the folder that was searched.</summary>
            public string Label { get; }

            private readonly string _path;
            private readonly Type _type;
            private readonly UnityEngine.Object _asset;

            public Result(string label, string path, Type type, UnityEngine.Object asset)
            {
                Label = label;
                _path = path;
                _type = type;
                _asset = asset;
            }

            public UnityEngine.Object Load()
            {
                return _asset != null ? _asset : LoadMain(_path, _type);
            }
        }

        public static bool TryFind(
            AbeProperty property,
            AssetSelectorAttribute attribute,
            out List<Result> results,
            out string error)
        {
            results = new List<Result>();
            error = null;

            // Without a folder, assets of installed packages would show up as well.
            string folder = string.IsNullOrEmpty(attribute.Folder)
                ? "Assets"
                : attribute.Folder.TrimEnd('/');

            if (!AssetDatabase.IsValidFolder(folder))
            {
                error = "The folder '" + folder + "' does not exist. Start with \"Assets/\".";
                return false;
            }

            if (!TryGetFieldValue(property, attribute, out object expected, out error))
                return false;

            Type type = property.ValueType;
            string filter = GetTypeFilter(type) + " " + attribute.Search;

            string[] guids = AssetDatabase.FindAssets(filter, new[] { folder });

            bool foundField = false;

            foreach (string path in guids.Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(path => path))
            {
                string label = GetLabel(path, folder);

                // Loading is slow, so only do it when the path does not answer everything.
                if (string.IsNullOrEmpty(attribute.Field) && IsMainAsset(path, type))
                {
                    results.Add(new Result(label, path, type, null));
                    continue;
                }

                foreach (UnityEngine.Object asset in LoadAll(path, type))
                {
                    if (!string.IsNullOrEmpty(attribute.Field) &&
                        !MatchesField(asset, attribute.Field, expected, ref foundField))
                    {
                        continue;
                    }

                    results.Add(new Result(
                        IsNamedAfterFile(asset, path) ? label : label + "/" + asset.name,
                        path,
                        type,
                        asset));
                }
            }

            if (!string.IsNullOrEmpty(attribute.Field) && !foundField && guids.Length > 0)
            {
                error = "No " + type.Name + " that was found has a member '" + attribute.Field + "'.";
                return false;
            }

            return true;
        }

        // ================================================================
        // Search
        // ================================================================

        private static string GetTypeFilter(Type type)
        {
            // The Project window does not know which components a prefab has.
            if (type == typeof(GameObject) || typeof(Component).IsAssignableFrom(type) || type.IsInterface)
                return "t:Prefab";

            return type == typeof(UnityEngine.Object) ? string.Empty : "t:" + type.Name;
        }

        private static bool IsMainAsset(string path, Type type)
        {
            if (typeof(Component).IsAssignableFrom(type))
                return false;

            Type mainType = AssetDatabase.GetMainAssetTypeAtPath(path);
            return mainType != null && type.IsAssignableFrom(mainType);
        }

        // Sprites of one texture and other sub assets have their own names.
        private static bool IsNamedAfterFile(UnityEngine.Object asset, string path)
        {
            return asset is Component ||
                   AssetDatabase.IsMainAsset(asset) ||
                   asset.name == Path.GetFileNameWithoutExtension(path);
        }

        private static UnityEngine.Object LoadMain(string path, Type type)
        {
            if (!typeof(Component).IsAssignableFrom(type))
                return AssetDatabase.LoadAssetAtPath(path, type);

            GameObject prefab = AssetDatabase.LoadAssetAtPath(path, typeof(GameObject)) as GameObject;
            return prefab != null ? prefab.GetComponent(type) : null;
        }

        private static IEnumerable<UnityEngine.Object> LoadAll(string path, Type type)
        {
            UnityEngine.Object main = LoadMain(path, type);

            if (main != null)
                yield return main;

            if (type == typeof(GameObject) || typeof(Component).IsAssignableFrom(type))
                yield break;

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset != null && asset != main && type.IsInstanceOfType(asset))
                    yield return asset;
            }
        }

        private static string GetLabel(string path, string folder)
        {
            string relative = path.StartsWith(folder + "/", StringComparison.Ordinal)
                ? path.Substring(folder.Length + 1)
                : path;

            string extension = Path.GetExtension(relative);
            return relative.Substring(0, relative.Length - extension.Length);
        }

        // ================================================================
        // Field
        // ================================================================

        private static bool TryGetFieldValue(
            AbeProperty property,
            AssetSelectorAttribute attribute,
            out object value,
            out string error)
        {
            value = attribute.Value;
            error = null;

            return !(value is string text) ||
                   !text.StartsWith("$", StringComparison.Ordinal) ||
                   AbeMemberResolver.TryReadUpwards(property, text.Substring(1), out value, out error);
        }

        internal static bool MatchesField(
            UnityEngine.Object asset,
            string field,
            object expected,
            ref bool foundField)
        {
            // The interesting data of a prefab is on its components.
            UnityEngine.Object[] owners = asset is GameObject gameObject
                ? gameObject.GetComponents(typeof(Component))
                : new[] { asset };

            foreach (UnityEngine.Object owner in owners)
            {
                if (owner == null || !AbeMemberResolver.TryRead(owner, field, out object value, out _))
                    continue;

                foundField = true;

                if (expected == null ? AbeConditionUtility.IsTrue(value, null) : AbeDropdownOptions.AreEqual(value, expected))
                    return true;
            }

            return false;
        }
    }
}
