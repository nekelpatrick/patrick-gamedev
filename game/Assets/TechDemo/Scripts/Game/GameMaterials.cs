using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    internal sealed class GameMaterials
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        private readonly List<Object> _owned = new List<Object>(16);
        private readonly Material _fallback;

        public GameMaterials()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.SetActive(false);
            Cube = cube.GetComponent<MeshFilter>().sharedMesh;
            _fallback = cube.GetComponent<MeshRenderer>().sharedMaterial;
            Object.Destroy(cube);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.SetActive(false);
            Quad = quad.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(quad);
            Glow = MakeGlow(64, false);
            Splat = MakeGlow(128, true);
            _owned.Add(Glow);
            _owned.Add(Splat);
        }

        public Mesh Cube { get; }

        public Mesh Quad { get; }

        public Texture2D Glow { get; }

        public Texture2D Splat { get; }

        public static int ColorProperty(Material material)
        {
            if (material != null && material.HasProperty(BaseColorId))
            {
                return BaseColorId;
            }
            return ColorId;
        }

        public Material Make(string path, string backup, Color color, Texture texture)
        {
            var template = Resources.Load<Material>(path);
            if (template == null && backup != null)
            {
                template = Resources.Load<Material>(backup);
            }
            if (template == null)
            {
                template = _fallback;
            }
            if (template == null)
            {
                return null;
            }
            var material = new Material(template);
            _owned.Add(material);
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, color);
            }
            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, color);
            }
            if (texture != null)
            {
                if (material.HasProperty(BaseMapId))
                {
                    material.SetTexture(BaseMapId, texture);
                }
                else
                {
                    material.mainTexture = texture;
                }
            }
            return material;
        }

        public void Release()
        {
            for (var i = 0; i < _owned.Count; i++)
            {
                if (_owned[i] != null)
                {
                    Object.Destroy(_owned[i]);
                }
            }
            _owned.Clear();
        }

        private static Texture2D MakeGlow(int size, bool ragged)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = ragged ? "Slag Splat" : "Slag Glow";
            var pixels = new Color32[size * size];
            var half = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - half) / half;
                    var dy = (y - half) / half;
                    var radius = Mathf.Sqrt(dx * dx + dy * dy);
                    if (ragged)
                    {
                        var angle = Mathf.Atan2(dy, dx);
                        var edge = 0.7f + 0.13f * Mathf.Sin(angle * 5f + 1.3f) + 0.07f * Mathf.Sin(angle * 11f + 0.4f) + 0.12f * (Mathf.PerlinNoise(x * 0.09f, y * 0.09f) - 0.5f);
                        radius /= Mathf.Max(0.2f, edge);
                    }
                    var alpha = Mathf.Clamp01(1f - radius);
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    if (ragged)
                    {
                        alpha = Mathf.Clamp01(alpha * 1.7f) * (0.62f + 0.38f * Mathf.PerlinNoise(x * 0.21f + 7.1f, y * 0.21f + 3.3f));
                    }
                    var value = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(value, value, value, value);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
