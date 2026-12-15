using UnityEngine;

namespace TechDemo
{
    internal sealed class HudArrow
    {
        private const int Texels = 32;

        private static readonly Vector2 Tail = new Vector2(5f, 4f);
        private static readonly Vector2 Tip = new Vector2(28f, 16f);
        private static readonly Vector2 Back = new Vector2(5f, 28f);

        private readonly Texture2D _texture;

        public HudArrow()
        {
            _texture = new Texture2D(Texels, Texels, TextureFormat.RGBA32, true, false);
            _texture.name = "Hud Arrow";
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.filterMode = FilterMode.Trilinear;
            _texture.hideFlags = HideFlags.DontSave;
            var pixels = new Color32[Texels * Texels];
            for (var y = 0; y < Texels; y++)
            {
                for (var x = 0; x < Texels; x++)
                {
                    pixels[y * Texels + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Cover(new Vector2(x + 0.5f, y + 0.5f))));
                }
            }
            _texture.SetPixels32(pixels);
            _texture.Apply(true, false);
            Sprite = Sprite.Create(_texture, new Rect(0f, 0f, Texels, Texels), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            Sprite.name = "Hud Arrow";
        }

        public Sprite Sprite { get; }

        public static float Cover(Vector2 point)
        {
            var inside = Mathf.Min(Edge(Tail, Tip, point), Mathf.Min(Edge(Tip, Back, point), Edge(Back, Tail, point)));
            return Mathf.Clamp01(inside + 0.5f);
        }

        public void Release()
        {
            if (Sprite != null)
            {
                Object.Destroy(Sprite);
            }
            if (_texture != null)
            {
                Object.Destroy(_texture);
            }
        }

        private static float Edge(Vector2 from, Vector2 to, Vector2 point)
        {
            var line = to - from;
            return (line.x * (point.y - from.y) - line.y * (point.x - from.x)) / line.magnitude;
        }
    }
}
