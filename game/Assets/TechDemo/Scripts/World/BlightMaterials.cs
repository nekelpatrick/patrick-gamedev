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
        public static readonly int AshColorId = Shader.PropertyToID("_AshColor");
        private static readonly int SwayId = Shader.PropertyToID("_Sway");
        private static readonly int ReachId = Shader.PropertyToID("_ReachMax");
        private static readonly int RecoilId = Shader.PropertyToID("_RecoilPush");
        private static readonly int TendrilLengthId = Shader.PropertyToID("_TendrilLength");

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

        public static bool PadLiving(Mesh mesh, Material[] materials)
        {
            if (mesh == null || materials == null)
            {
                return false;
            }
            var share = -1f;
            var length = 0f;
            for (var i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                if (!Living(material))
                {
                    continue;
                }
                share = Mathf.Max(share, BlightLife.DeformShare(material.GetFloat(SwayId), material.GetFloat(ReachId), material.GetFloat(RecoilId)));
                length = Mathf.Max(length, material.GetFloat(TendrilLengthId));
            }
            if (share < 0f)
            {
                return false;
            }
            var span = 0f;
            var colors = mesh.colors;
            for (var i = 0; i < colors.Length; i++)
            {
                if (colors[i].a < 0.999f && colors[i].b > span)
                {
                    span = colors[i].b;
                }
            }
            mesh.bounds = BlightLife.Padded(mesh.bounds, BlightLife.FleshPad(span * length, share));
            return true;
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
