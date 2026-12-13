using UnityEngine;

namespace TechDemo
{
    public static class BlightMaterials
    {
        public const string FleshPath = DemoPaths.Materials + "BlightFlesh";
        public const string BonePath = DemoPaths.Materials + "BlightBone";
        public const string SinewPath = DemoPaths.Materials + "BlightSinew";
        public const string CinderPath = DemoPaths.Materials + "BlightCinder";
        public const string CrustPath = DemoPaths.Materials + "BlightCrust";
        public const string ShaderName = "TechDemo/BlightFlesh";

        public static readonly int AshId = Shader.PropertyToID("_Ash");

        private static Material _flesh;
        private static Material _bone;
        private static Material _sinew;
        private static Material _cinder;
        private static Material _crust;

        public static Material Flesh(ArenaMaterials fallback)
        {
            return Pick(ref _flesh, FleshPath, fallback != null ? fallback.Tumor : null);
        }

        public static Material Bone(ArenaMaterials fallback)
        {
            return Pick(ref _bone, BonePath, fallback != null ? fallback.TumorDead : null);
        }

        public static Material Sinew(ArenaMaterials fallback)
        {
            return Pick(ref _sinew, SinewPath, fallback != null ? fallback.TumorBlack : null);
        }

        public static Material Cinder(ArenaMaterials fallback)
        {
            return Pick(ref _cinder, CinderPath, fallback != null ? fallback.IronBlack : null);
        }

        public static Material Crust(ArenaMaterials fallback)
        {
            return Pick(ref _crust, CrustPath, Sinew(fallback));
        }

        public static bool Living(Material material)
        {
            return material != null && material.shader != null && material.shader.name == ShaderName;
        }

        private static Material Pick(ref Material cached, string path, Material fallback)
        {
            if (cached == null)
            {
                var loaded = Resources.Load<Material>(path);
                if (loaded != null && loaded.shader != null && loaded.shader.isSupported)
                {
                    cached = loaded;
                }
            }
            return cached != null ? cached : fallback;
        }
    }
}
