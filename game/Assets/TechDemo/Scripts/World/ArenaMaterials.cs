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

        private Material _litTemplate;

        private ArenaMaterials()
        {
        }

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
            GlowTexture = BuildGlowTexture();
            PuffTexture = BuildPuffTexture();
            _litTemplate = FirstLit();
            Stone = Lit(DemoPaths.StoneMaterial, new Color(0.42f, 0.4f, 0.36f), 0f, 0.12f, null);
            Cobble = Lit(DemoPaths.CobbleMaterial, new Color(0.36f, 0.34f, 0.31f), 0f, 0.15f, null);
            Wood = Lit(DemoPaths.WoodMaterial, new Color(0.38f, 0.27f, 0.17f), 0f, 0.1f, null);
            Iron = Lit(DemoPaths.IronMaterial, new Color(0.25f, 0.24f, 0.23f), 0.6f, 0.38f, null);
            Dirt = Lit(DemoPaths.DirtMaterial, new Color(0.29f, 0.22f, 0.16f), 0f, 0.08f, null);
            Banner = Lit(DemoPaths.BannerMaterial, Color.white, 0f, 0.1f, BuildBannerTexture());
            if (Banner != null && Banner.HasProperty(CullId))
            {
                Banner = new Material(Banner);
                Banner.name = "Banner Two Sided";
                Banner.SetFloat(CullId, 0f);
            }
            StoneDark = Tinted(Stone, new Color(0.6f, 0.58f, 0.56f), "Stone Dark");
            StoneRust = Tinted(Stone, new Color(0.62f, 0.42f, 0.32f), "Stone Rust");
            StoneBlack = Tinted(Stone, new Color(0.11f, 0.085f, 0.07f), "Stone Black");
            WoodDark = Tinted(Wood, new Color(0.55f, 0.5f, 0.47f), "Wood Dark");
            WoodBlack = Tinted(Wood, new Color(0.24f, 0.21f, 0.2f), "Wood Black");
            IronRust = Tinted(Iron, new Color(0.95f, 0.5f, 0.32f), "Iron Rust");
            Bronze = Tinted(Iron, new Color(1f, 0.74f, 0.4f), "Bronze");
            DirtDark = Tinted(Dirt, new Color(0.62f, 0.58f, 0.55f), "Dirt Dark");
            LoadEffects();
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
            var material = new Material(source);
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
            Material material = null;
            if (_litTemplate != null)
            {
                material = new Material(_litTemplate);
                SetMainTexture(material, fallbackTexture);
                if (material.HasProperty(BumpMapId))
                {
                    material.SetTexture(BumpMapId, null);
                }
                if (material.HasProperty(CutoffId))
                {
                    material.SetFloat(CutoffId, 0f);
                }
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Simple Lit");
                }
                if (shader == null)
                {
                    return null;
                }
                material = new Material(shader);
                if (fallbackTexture != null)
                {
                    SetMainTexture(material, fallbackTexture);
                }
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
