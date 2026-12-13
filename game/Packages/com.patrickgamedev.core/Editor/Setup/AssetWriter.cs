using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Editor
{
    public static class AssetWriter
    {
        private const string AssetsRoot = "Assets";
        private const string PackagesRoot = "Packages";
        private const string MaterialExtension = ".mat";
        private const string MetaExtension = ".meta";

        private static readonly char[] ReservedCharacters = { ':', '*', '?', '"', '<', '>', '|' };
        private static readonly string[] DeviceNames = { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" };

        public static bool EnsureFolder(string folder)
        {
            return CreateMissing(ProjectPath(folder));
        }

        public static string DiskPath(string assetPath)
        {
            var path = ProjectPath(assetPath);
            if (IsInPackages(path))
            {
                return Path.GetFullPath(path);
            }
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
        }

        public static bool WriteBytesIfChanged(string assetPath, byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }
            var path = ProjectPath(assetPath);
            CreateMissing(Parent(path));
            var disk = DiskPath(path);
            var exists = File.Exists(disk);
            if (exists && SameBytes(File.ReadAllBytes(disk), bytes))
            {
                if (AssetImporter.GetAtPath(path) == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    RequireImported(path);
                }
                return false;
            }
            File.WriteAllBytes(disk, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            RequireImported(path);
            SetupLog.Change((exists ? "updated " : "created ") + path);
            return true;
        }

        private static void RequireImported(string path)
        {
            if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets)) || AssetImporter.GetAtPath(path) == null)
            {
                throw new InvalidOperationException(path + " is on disk but Unity did not import it");
            }
        }

        public static Material EnsureMaterial(string assetPath, Shader shader, Action<Material> configure)
        {
            if (shader == null)
            {
                throw new ArgumentNullException(nameof(shader));
            }
            var path = ProjectPath(assetPath);
            if (!path.EndsWith(MaterialExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(assetPath + " does not end with " + MaterialExtension);
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                if (File.Exists(DiskPath(path)))
                {
                    throw new InvalidOperationException(path + " exists but does not load as a material, so setup will not overwrite it");
                }
                material = CreateMaterial(path, shader);
            }
            var before = EditorJsonUtility.ToJson(material);
            if (material.shader != shader)
            {
                material.shader = shader;
            }
            configure?.Invoke(material);
            if (EditorJsonUtility.ToJson(material) == before)
            {
                SetupLog.Info("material " + path + " unchanged");
                return material;
            }
            EditorUtility.SetDirty(material);
            SetupLog.Change("material " + path + " configured (keywords " + Keywords(material) + ")");
            return material;
        }

        public static void ResetToShaderDefaults(Material material)
        {
            if (material == null)
            {
                throw new ArgumentNullException(nameof(material));
            }
            var shader = material.shader;
            var count = shader.GetPropertyCount();
            for (var i = 0; i < count; i++)
            {
                var name = shader.GetPropertyName(i);
                switch (shader.GetPropertyType(i))
                {
                    case ShaderPropertyType.Float:
                    case ShaderPropertyType.Range:
                        material.SetFloat(name, shader.GetPropertyDefaultFloatValue(i));
                        break;
                    case ShaderPropertyType.Int:
                        material.SetInteger(name, shader.GetPropertyDefaultIntValue(i));
                        break;
                    case ShaderPropertyType.Color:
                        material.SetColor(name, shader.GetPropertyDefaultVectorValue(i));
                        break;
                    case ShaderPropertyType.Vector:
                        material.SetVector(name, shader.GetPropertyDefaultVectorValue(i));
                        break;
                }
            }
        }

        public static T FindAssetIn<T>(string folder, string name) where T : Object
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            var root = ProjectPath(folder);
            if (!AssetDatabase.IsValidFolder(root))
            {
                return null;
            }
            var guids = AssetDatabase.FindAssets(name + " t:" + typeof(T).Name, new[] { root });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (Path.GetFileNameWithoutExtension(path) != name || Parent(path) != root)
                {
                    continue;
                }
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null)
                {
                    return asset;
                }
            }
            return null;
        }

        private static Material CreateMaterial(string path, Shader shader)
        {
            CreateMissing(Parent(path));
            var material = new Material(shader);
            material.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new InvalidOperationException("could not create material " + path);
            }
            SetupLog.Change("created material " + path);
            return material;
        }

        private static bool CreateMissing(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return false;
            }
            var slash = folder.LastIndexOf('/');
            var parent = slash > 0 ? folder.Substring(0, slash) : string.Empty;
            if (parent.Length == 0 || parent == PackagesRoot)
            {
                throw new ArgumentException(folder + " is a missing root or package folder, which setup cannot create");
            }
            CreateMissing(parent);
            if (IsInPackages(folder))
            {
                Directory.CreateDirectory(Path.GetFullPath(folder));
                AssetDatabase.ImportAsset(folder, ImportAssetOptions.ForceSynchronousImport);
            }
            else
            {
                if (File.Exists(Path.GetFullPath(folder)))
                {
                    throw new InvalidOperationException("could not create folder " + folder + ", a file already has that name");
                }
                var made = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1)));
                if (made != folder)
                {
                    if (!string.IsNullOrEmpty(made) && AssetDatabase.IsValidFolder(made))
                    {
                        AssetDatabase.DeleteAsset(made);
                    }
                    throw new InvalidOperationException("could not create folder " + folder + ", Unity made " + made);
                }
            }
            if (!AssetDatabase.IsValidFolder(folder))
            {
                throw new InvalidOperationException("could not create folder " + folder);
            }
            SetupLog.Change("created folder " + folder);
            return true;
        }

        private static string ProjectPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("asset path is empty");
            }
            var normalized = path.Replace('\\', '/').TrimEnd('/');
            var inAssets = normalized == AssetsRoot || normalized.StartsWith(AssetsRoot + "/", StringComparison.Ordinal);
            if (!inAssets && !IsInPackages(normalized))
            {
                throw new ArgumentException(path + " is outside Assets/ and Packages/");
            }
            if (normalized.EndsWith(MetaExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(path + " is a .meta file, which only Unity writes");
            }
            var segments = normalized.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    throw new ArgumentException(path + " has an empty or relative segment");
                }
                var last = segment[segment.Length - 1];
                if (last == '.' || last == ' ')
                {
                    throw new ArgumentException(path + " has a segment that ends with a dot or a space, which Windows drops");
                }
                if (segment.IndexOfAny(ReservedCharacters) >= 0 || HasControlCharacter(segment) || IsDeviceName(segment))
                {
                    throw new ArgumentException(path + " has a segment that Windows does not allow as a file name");
                }
                if (IsIgnoredByUnity(segment))
                {
                    throw new ArgumentException(path + " has a segment that Unity does not import (a leading dot, a trailing ~, cvs or .tmp)");
                }
            }
            return normalized;
        }

        private static bool HasControlCharacter(string segment)
        {
            for (var i = 0; i < segment.Length; i++)
            {
                if (segment[i] < ' ')
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsDeviceName(string segment)
        {
            var dot = segment.IndexOf('.');
            var stem = (dot >= 0 ? segment.Substring(0, dot) : segment).TrimEnd(' ');
            for (var i = 0; i < DeviceNames.Length; i++)
            {
                if (string.Equals(stem, DeviceNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            if (stem.Length == 4 && char.IsDigit(stem[3]))
            {
                var prefix = stem.Substring(0, 3);
                return string.Equals(prefix, "COM", StringComparison.OrdinalIgnoreCase) || string.Equals(prefix, "LPT", StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        private static bool IsIgnoredByUnity(string segment)
        {
            return segment[0] == '.'
                || segment[segment.Length - 1] == '~'
                || string.Equals(segment, "cvs", StringComparison.OrdinalIgnoreCase)
                || segment.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsInPackages(string path)
        {
            return path.StartsWith(PackagesRoot + "/", StringComparison.Ordinal);
        }

        private static string Parent(string path)
        {
            var slash = path.LastIndexOf('/');
            if (slash <= 0)
            {
                throw new ArgumentException(path + " has no parent folder");
            }
            return path.Substring(0, slash);
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }
            for (var i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static string Keywords(Material material)
        {
            var keywords = material.shaderKeywords;
            return keywords.Length == 0 ? "none" : string.Join(" ", keywords);
        }
    }
}
