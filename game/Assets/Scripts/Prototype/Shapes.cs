using UnityEngine;

namespace Prototype
{
    public static class Shapes
    {
        private const int Size = 64;

        private static Sprite _square;
        private static Sprite _circle;
        private static Material _spriteMaterial;

        public static Sprite Square
        {
            get
            {
                if (_square == null)
                {
                    _square = Build(false);
                }
                return _square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    _circle = Build(true);
                }
                return _circle;
            }
        }

        public static Material SpriteMaterial
        {
            get
            {
                if (_spriteMaterial == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null)
                    {
                        shader = Shader.Find("Sprites/Default");
                    }
                    _spriteMaterial = new Material(shader);
                }
                return _spriteMaterial;
            }
        }

        private static Sprite Build(bool round)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[Size * Size];
            var center = (Size - 1) * 0.5f;
            var radiusSqr = Size * 0.5f * Size * 0.5f;
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var inside = !round || dx * dx + dy * dy <= radiusSqr;
                    pixels[y * Size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
