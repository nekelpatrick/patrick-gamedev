using UnityEngine;

namespace TechDemo
{
    public static class RootMaterials
    {
        public const string RootPath = DemoPaths.Materials + "BlightRoot";
        public const string TarPath = DemoPaths.Materials + "BlightTar";
        public const string ShaderName = "TechDemo/BlightRoot";

        public static Material Root(ArenaMaterials fallback)
        {
            return Load(RootPath, fallback != null ? fallback.TumorBlack : null);
        }

        public static Material Tar(ArenaMaterials fallback)
        {
            return Load(TarPath, fallback != null ? fallback.IronBlack : null);
        }

        public static bool Usable(Material material)
        {
            return material != null && material.shader != null && material.shader.isSupported && material.shader.name == ShaderName;
        }

        private static Material Load(string path, Material fallback)
        {
            var material = Resources.Load<Material>(path);
            if (Usable(material))
            {
                return material;
            }
            Debug.LogWarning("RootMaterials: " + path + " is missing or unsupported, roots fall back to a plain material");
            return fallback;
        }
    }
}
