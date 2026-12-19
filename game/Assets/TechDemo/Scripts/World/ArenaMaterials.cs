using System.Collections.Generic;
using PatrickGamedev.Core.Rendering;
using UnityEngine;

namespace TechDemo
{
    public sealed class ArenaMaterials
    {
        public static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        public static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        public static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        public static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        public static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        public static readonly int CullId = Shader.PropertyToID("_Cull");
        public static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        public static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        public static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        public static readonly int SpecularHighlightsId = Shader.PropertyToID("_SpecularHighlights");
        public static readonly int EnvironmentReflectionsId = Shader.PropertyToID("_EnvironmentReflections");

        public const string NoSpecularKeyword = "_SPECULARHIGHLIGHTS_OFF";
        public const string NoReflectionsKeyword = "_ENVIRONMENTREFLECTIONS_OFF";

        public const int DecalCorpses = 0;
        public const int DecalTemplar = 1;
        public const int DecalBones = 2;
        public const int DecalKinds = 3;
        public const float DecalSmoothness = 0.4f;

        public const string PropFadePath = DemoPaths.Materials + "PropFade";
        public const string PropFadeShaderName = OccluderFade.ShaderName;

        private const string DecalMaterialPath = DemoPaths.Materials + "Decal";
        private const string ThornMaterialPath = DemoPaths.Materials + "RustThorn";
        private const string LitShaderName = "Universal Render Pipeline/Lit";

        private readonly List<Object> _created = new List<Object>(48);
        private Material _litTemplate;
        private OccluderFadeSwap _fade;

        private ArenaMaterials()
        {
        }

        public int FadedCount => _fade != null ? _fade.Count : 0;

        public Material Stone { get; private set; }
        public Material StoneDark { get; private set; }
        public Material StoneRust { get; private set; }
        public Material StoneBlack { get; private set; }
        public Material Cobble { get; private set; }
        public Material Wood { get; private set; }
        public Material WoodDark { get; private set; }
        public Material WoodBlack { get; private set; }
        public Material Iron { get; private set; }
        public Material IronRust { get; private set; }
        public Material Bronze { get; private set; }
        public Material Dirt { get; private set; }
        public Material DirtDark { get; private set; }
        public Material Banner { get; private set; }
        public Material IronBlack { get; private set; }
        public Material ThornRust { get; private set; }
        public Material WoodCharred { get; private set; }
        public Material Thatch { get; private set; }
        public Material Daub { get; private set; }
        public Material Rag { get; private set; }
        public Material Earth { get; private set; }
        public Material GraveEarth { get; private set; }
        public Material PitFloor { get; private set; }
        public Material Cliff { get; private set; }
        public Material CliffTop { get; private set; }
        public Material Tumor { get; private set; }
        public Material TumorBlack { get; private set; }
        public Material TumorDead { get; private set; }
        public Material StoneChar { get; private set; }
        public Material DaubCold { get; private set; }
        public Material WoodCold { get; private set; }
        public Material ThatchCold { get; private set; }
        public Material StoneCold { get; private set; }
        public Material[] Decals { get; } = new Material[DecalKinds];
        public bool DecalsFromAsset { get; private set; }
        public Material FxFire { get; private set; }
        public Material FxEmber { get; private set; }
        public Material FxGlow { get; private set; }
        public Material FxSmoke { get; private set; }
        public Texture2D GlowTexture { get; private set; }
        public Texture2D PuffTexture { get; private set; }

        public static ArenaMaterials Load()
        {
            var set = new ArenaMaterials();
            set.LoadAll();
            return set;
        }

        public void Release()
        {
            for (var i = 0; i < _created.Count; i++)
            {
                ArenaKit.Free(_created[i]);
            }
            _created.Clear();
            if (_fade != null)
            {
                _fade.Release();
                _fade = null;
            }
        }

        public static Material[] Set(Material a)
        {
            return new[] { a };
        }

        public static Material[] Set(Material a, Material b)
        {
            return new[] { a, b };
        }

        public static Material[] Set(Material a, Material b, Material c)
        {
            return new[] { a, b, c };
        }

        public static Material[] Set(Material a, Material b, Material c, Material d)
        {
            return new[] { a, b, c, d };
        }

        public static void Assign(Renderer renderer, Material[] materials)
        {
            Material first = null;
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null)
                {
                    first = materials[i];
                    break;
                }
            }
            if (first == null)
            {
                renderer.enabled = false;
                return;
            }
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    materials[i] = first;
                }
            }
            renderer.sharedMaterials = materials;
        }

        public static Material Tinted(Material source, Color tint, string name)
        {
            if (source == null)
            {
                return null;
            }
            var material = new Material(source);
            material.name = name;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, source.GetColor(BaseColorId) * tint);
            }
            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, source.GetColor(ColorId) * tint);
            }
            return material;
        }

        private void LoadAll()
        {
            GlowTexture = Keep(BuildGlowTexture());
            PuffTexture = Keep(BuildPuffTexture());
            _litTemplate = FirstLit();
            Stone = Lit(DemoPaths.StoneMaterial, new Color(0.42f, 0.4f, 0.36f), 0f, 0.12f, null);
            Cobble = Lit(DemoPaths.CobbleMaterial, new Color(0.36f, 0.34f, 0.31f), 0f, 0.15f, null);
            Wood = Lit(DemoPaths.WoodMaterial, new Color(0.38f, 0.27f, 0.17f), 0f, 0.1f, null);
            Iron = Lit(DemoPaths.IronMaterial, new Color(0.25f, 0.24f, 0.23f), 0.6f, 0.38f, null);
            Dirt = Lit(DemoPaths.DirtMaterial, new Color(0.29f, 0.22f, 0.16f), 0f, 0.08f, null);
            Banner = Lit(DemoPaths.BannerMaterial, Color.white, 0f, 0.1f, Keep(BuildBannerTexture()));
            if (Banner != null && Banner.HasProperty(CullId))
            {
                Banner = Keep(new Material(Banner));
                Banner.name = "Banner Two Sided";
                Banner.SetFloat(CullId, 0f);
            }
            StoneDark = Keep(Tinted(Stone, new Color(0.36f, 0.28f, 0.22f), "Stone Dark"));
            StoneRust = Keep(Tinted(Stone, new Color(0.62f, 0.42f, 0.32f), "Stone Rust"));
            StoneBlack = Keep(Tinted(Stone, new Color(0.11f, 0.085f, 0.07f), "Stone Black"));
            WoodDark = Keep(Tinted(Wood, new Color(0.55f, 0.5f, 0.47f), "Wood Dark"));
            WoodBlack = Keep(Tinted(Wood, new Color(0.24f, 0.21f, 0.2f), "Wood Black"));
            IronRust = Keep(Tinted(Iron, new Color(0.95f, 0.5f, 0.32f), "Iron Rust"));
            Bronze = Keep(Tinted(Iron, new Color(1f, 0.74f, 0.4f), "Bronze"));
            DirtDark = Keep(Tinted(Dirt, new Color(0.62f, 0.58f, 0.55f), "Dirt Dark"));
            IronBlack = Keep(Tinted(Iron, new Color(0.2f, 0.17f, 0.155f), "Iron Black"));
            var thorn = Resources.Load<Material>(ThornMaterialPath);
            ThornRust = thorn != null ? thorn : IronRust;
            WoodCharred = Keep(Tinted(Wood, new Color(0.13f, 0.11f, 0.1f), "Wood Charred"));
            Thatch = Keep(Tinted(Dirt, new Color(0.31f, 0.26f, 0.21f), "Thatch Burnt"));
            Daub = Keep(Tinted(Dirt, new Color(0.55f, 0.5f, 0.45f), "Daub"));
            Rag = Keep(Tinted(Banner, new Color(0.46f, 0.4f, 0.34f), "Rag"));
            Earth = Keep(Tinted(Dirt, new Color(0.78f, 0.7f, 0.62f), "Earth"));
            GraveEarth = Surface(Keep(Tinted(Dirt, new Color(1.3f, 1.16f, 1.02f), "Grave Earth")), 0.04f, 1.5f);
            PitFloor = Keep(Tinted(Dirt, new Color(0.3f, 0.26f, 0.23f), "Pit Floor"));
            Cliff = Keep(Tinted(Stone, new Color(0.48f, 0.43f, 0.4f), "Cliff"));
            CliffTop = Keep(Tinted(Dirt, new Color(0.42f, 0.38f, 0.35f), "Cliff Top"));
            Tumor = Surface(Keep(Tinted(Dirt, new Color(0.94f, 0.82f, 0.8f), "Tumor")), 0.24f, 1.25f);
            StoneChar = Keep(Tinted(Stone, new Color(0.17f, 0.13f, 0.105f), "Stone Char"));
            DaubCold = Keep(Tinted(Daub, AldeiaGloom.Shade(0.8f), "Daub Cold"));
            WoodCold = Keep(Tinted(WoodCharred, AldeiaGloom.Shade(0.8f), "Wood Cold"));
            ThatchCold = Keep(Tinted(Thatch, AldeiaGloom.Shade(0.78f), "Thatch Cold"));
            StoneCold = Keep(Tinted(StoneDark, AldeiaGloom.Shade(0.86f), "Stone Cold"));
            TumorBlack = Surface(Keep(Tinted(Dirt, new Color(0.42f, 0.38f, 0.38f), "Tumor Black")), 0.2f, 1.25f);
            TumorDead = Surface(Keep(Tinted(Stone, new Color(0.86f, 0.83f, 0.8f), "Tumor Dead")), 0.05f, 1f);
            LoadDecals();
            LoadEffects();
            LoadFade();
        }

        private void LoadFade()
        {
            var template = Resources.Load<Material>(PropFadePath);
            _fade = new OccluderFadeSwap(template != null ? template.shader : null, LitShaderName);
            if (!_fade.Usable)
            {
                return;
            }
            WoodBlack = _fade.FadeOf(WoodBlack);
            WoodCharred = _fade.FadeOf(WoodCharred);
            WoodCold = _fade.FadeOf(WoodCold);
            WoodDark = _fade.FadeOf(WoodDark);
            Daub = _fade.FadeOf(Daub);
            DaubCold = _fade.FadeOf(DaubCold);
            Thatch = _fade.FadeOf(Thatch);
            ThatchCold = _fade.FadeOf(ThatchCold);
            StoneDark = _fade.FadeOf(StoneDark);
            StoneCold = _fade.FadeOf(StoneCold);
            StoneChar = _fade.FadeOf(StoneChar);
            Banner = _fade.FadeOf(Banner);
        }

        private T Keep<T>(T item) where T : Object
        {
            if (item != null)
            {
                _created.Add(item);
            }
            return item;
        }

        private static Material Surface(Material material, float smoothness, float bump)
        {
            if (material == null)
            {
                return null;
            }
            if (material.HasProperty(SmoothnessId))
            {
                material.SetFloat(SmoothnessId, smoothness);
            }
            if (material.HasProperty(MetallicId))
            {
                material.SetFloat(MetallicId, 0f);
            }
            if (material.HasProperty(BumpScaleId))
            {
                material.SetFloat(BumpScaleId, bump);
            }
            return material;
        }

        private void LoadDecals()
        {
            var template = Resources.Load<Material>(DecalMaterialPath);
            DecalsFromAsset = Usable(template);
            if (!DecalsFromAsset)
            {
                template = Resources.Load<Material>(DemoPaths.BannerMaterial);
                if (!Usable(template))
                {
                    template = Resources.Load<Material>(DemoPaths.CardMaterial);
                }
                if (!Usable(template))
                {
                    template = null;
                }
            }
            var paths = new[] { DemoPaths.DecalCorpses, DemoPaths.DecalDeadTemplar, DemoPaths.DecalBones };
            var names = new[] { "Decal Corpses", "Decal Templar", "Decal Bones" };
            for (var i = 0; i < DecalKinds; i++)
            {
                var texture = Resources.Load<Texture2D>(paths[i]);
                if (template == null || texture == null)
                {
                    Decals[i] = null;
                    continue;
                }
                var material = Keep(new Material(template));
                material.name = names[i];
                SetMainTexture(material, texture);
                if (!DecalsFromAsset)
                {
                    if (material.HasProperty(BaseColorId))
                    {
                        material.SetColor(BaseColorId, new Color(0.9f, 0.86f, 0.82f, 1f));
                    }
                    if (material.HasProperty(CutoffId))
                    {
                        material.SetFloat(CutoffId, 0.42f);
                    }
                    if (material.HasProperty(SmoothnessId))
                    {
                        material.SetFloat(SmoothnessId, 0.08f);
                    }
                    if (material.HasProperty(EmissionColorId))
                    {
                        material.SetColor(EmissionColorId, Color.black);
                    }
                    if (material.HasProperty(BumpMapId))
                    {
                        material.SetTexture(BumpMapId, null);
                    }
                }
                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, material.GetColor(BaseColorId) * DecalTint(i));
                }
                if (material.HasProperty(SmoothnessId))
                {
                    material.SetFloat(SmoothnessId, DecalSmoothness);
                }
                Dull(material);
                Decals[i] = material;
            }
        }

        internal static Color DecalTint(int kind)
        {
            return Color.white;
        }

        internal static void Dull(Material material)
        {
            if (material.HasProperty(SpecularHighlightsId))
            {
                material.SetFloat(SpecularHighlightsId, 0f);
                material.EnableKeyword(NoSpecularKeyword);
            }
            if (material.HasProperty(EnvironmentReflectionsId))
            {
                material.SetFloat(EnvironmentReflectionsId, 0f);
                material.EnableKeyword(NoReflectionsKeyword);
            }
        }

        private static bool Usable(Material material)
        {
            if (material == null || material.shader == null || !material.shader.isSupported)
            {
                return false;
            }
            return material.HasProperty(BaseMapId) || material.HasProperty(MainTexId);
        }

        private void LoadEffects()
        {
            var additive = Resources.Load<Material>(DemoPaths.FxAdditiveMaterial);
            var alpha = Resources.Load<Material>(DemoPaths.FxAlphaMaterial);
            if (additive != null)
            {
                FxFire = Effect(additive, new Color(1.7f, 1.7f, 1.7f, 1f), "Fx Fire", false);
                FxEmber = Effect(additive, new Color(2.4f, 2.4f, 2.4f, 1f), "Fx Ember", false);
                FxGlow = Effect(additive, Color.white, "Fx Glow", true);
            }
            if (alpha != null)
            {
                FxSmoke = Effect(alpha, Color.white, "Fx Smoke", false);
                if (FxSmoke != null && !HasTexture(alpha))
                {
                    SetMainTexture(FxSmoke, PuffTexture);
                }
            }
        }

        private Material Effect(Material source, Color color, string name, bool forceGlowTexture)
        {
            var material = Keep(new Material(source));
            material.name = name;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, color);
            }
            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, color);
            }
            if (forceGlowTexture || !HasTexture(source))
            {
                SetMainTexture(material, GlowTexture);
            }
            return material;
        }

        private static bool HasTexture(Material material)
        {
            if (material.HasProperty(BaseMapId) && material.GetTexture(BaseMapId) != null)
            {
                return true;
            }
            return material.HasProperty(MainTexId) && material.GetTexture(MainTexId) != null;
        }

        private static void SetMainTexture(Material material, Texture texture)
        {
            if (material.HasProperty(BaseMapId))
            {
                material.SetTexture(BaseMapId, texture);
            }
            if (material.HasProperty(MainTexId))
            {
                material.SetTexture(MainTexId, texture);
            }
        }

        private Material Lit(string path, Color fallbackColor, float metallic, float smoothness, Texture2D fallbackTexture)
        {
            var asset = Resources.Load<Material>(path);
            if (asset != null)
            {
                return asset;
            }
            if (_litTemplate == null)
            {
                return null;
            }
            var material = Keep(new Material(_litTemplate));
            SetMainTexture(material, fallbackTexture);
            if (material.HasProperty(BumpMapId))
            {
                material.SetTexture(BumpMapId, null);
            }
            if (material.HasProperty(CutoffId))
            {
                material.SetFloat(CutoffId, 0f);
            }
            material.name = path + " (fallback)";
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, fallbackColor);
            }
            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, fallbackColor);
            }
            if (material.HasProperty(MetallicId))
            {
                material.SetFloat(MetallicId, metallic);
            }
            if (material.HasProperty(SmoothnessId))
            {
                material.SetFloat(SmoothnessId, smoothness);
            }
            return material;
        }

        private static Material FirstLit()
        {
            var paths = new[]
            {
                DemoPaths.StoneMaterial, DemoPaths.CobbleMaterial, DemoPaths.WoodMaterial, DemoPaths.IronMaterial,
                DemoPaths.DirtMaterial, DemoPaths.BannerMaterial, DemoPaths.CardMaterial
            };
            for (var i = 0; i < paths.Length; i++)
            {
                var material = Resources.Load<Material>(paths[i]);
                if (material != null)
                {
                    return material;
                }
            }
            return null;
        }

        private static Texture2D BuildGlowTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = "Arena Glow";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) / size * 2f - 1f;
                    var dy = (y + 0.5f) / size * 2f - 1f;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    a *= a;
                    var b = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, b);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D BuildPuffTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = "Arena Puff";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f) / size * 2f - 1f;
                    var dy = (y + 0.5f) / size * 2f - 1f;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    var noise = Mathf.PerlinNoise(x * 0.11f + 3.7f, y * 0.11f + 9.1f);
                    var a = Mathf.Clamp01(1f - d * (0.85f + 0.4f * noise));
                    a = a * a * (3f - 2f * a);
                    var shade = (byte)Mathf.RoundToInt(Mathf.Lerp(200f, 255f, noise));
                    pixels[y * size + x] = new Color32(shade, shade, shade, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D BuildBannerTexture()
        {
            const int width = 128;
            const int height = 192;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            texture.name = "Arena Banner";
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            var cloth = new Color(0.86f, 0.82f, 0.72f);
            var stain = new Color(0.45f, 0.36f, 0.28f);
            var cross = new Color(0.6f, 0.07f, 0.05f);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var u = (x + 0.5f) / width;
                    var v = (y + 0.5f) / height;
                    var weave = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.08f + Mathf.PerlinNoise(x * 0.05f + 7f, y * 0.05f) * 0.1f;
                    var color = cloth * (0.92f + weave);
                    var grime = Mathf.Clamp01((0.32f - v) * 2.2f) * Mathf.PerlinNoise(x * 0.09f, y * 0.09f + 3f);
                    color = Color.Lerp(color, stain, grime);
                    var vertical = Mathf.Abs(u - 0.5f) < 0.085f && v > 0.18f && v < 0.88f;
                    var horizontal = Mathf.Abs(v - 0.64f) < 0.06f && u > 0.16f && u < 0.84f;
                    if (vertical || horizontal)
                    {
                        color = cross * (0.88f + weave);
                    }
                    color.a = 1f;
                    pixels[y * width + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
