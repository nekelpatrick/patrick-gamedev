using UnityEngine;

namespace Prototype
{
    public static class Shapes
    {
        private const int Size = 64;
        private const int EmberSize = 16;
        private const int RingSize = 256;
        private const int FrameWidth = 5;
        private const byte FrameShade = 150;
        private const float RingHole = 0.8f;
        private const int SlashSize = 128;
        private const float SlashHalfAngle = 65f;
        private const float SlashHole = 0.55f;

        private static Sprite _square;
        private static Sprite _framedSquare;
        private static Sprite _circle;
        private static Sprite _ring;
        private static Sprite _arrow;
        private static Sprite _embers;
        private static Sprite _slash;
        private static Material _spriteMaterial;

        public static Sprite Square
        {
            get
            {
                if (_square == null)
                {
                    _square = Build(false, false, 0f, Size);
                }
                return _square;
            }
        }

        public static Sprite FramedSquare
        {
            get
            {
                if (_framedSquare == null)
                {
                    _framedSquare = Build(false, true, 0f, Size);
                }
                return _framedSquare;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    _circle = Build(true, false, 0f, Size);
                }
                return _circle;
            }
        }

        public static Sprite Ring
        {
            get
            {
                if (_ring == null)
                {
                    _ring = Build(true, false, RingHole, RingSize);
                }
                return _ring;
            }
        }

        public static Sprite Arrow
        {
            get
            {
                if (_arrow == null)
                {
                    _arrow = BuildArrow(Size);
                }
                return _arrow;
            }
        }

        public static Sprite Embers
        {
            get
            {
                if (_embers == null)
                {
                    _embers = BuildEmbers(EmberSize);
                }
                return _embers;
            }
        }

        public static Sprite Slash
        {
            get
            {
                if (_slash == null)
                {
                    _slash = BuildSlash(SlashSize);
                }
                return _slash;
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

        private static Sprite Build(bool round, bool framed, float hole, int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = hole > 0f ? FilterMode.Bilinear : FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radiusSqr = size * 0.5f * size * 0.5f;
            var holeSqr = radiusSqr * hole * hole;
            var clear = new Color32(0, 0, 0, 0);
            var white = new Color32(255, 255, 255, 255);
            var frame = new Color32(FrameShade, FrameShade, FrameShade, 255);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var distanceSqr = dx * dx + dy * dy;
                    var inside = !round || (distanceSqr <= radiusSqr && distanceSqr >= holeSqr);
                    var edge = framed && (x < FrameWidth || y < FrameWidth || x >= size - FrameWidth || y >= size - FrameWidth);
                    pixels[y * size + x] = !inside ? clear : edge ? frame : white;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildEmbers(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            Color32 body = Theme.EmberBodyColor;
            Color32 eye = Theme.EmberEyeColor;
            var eyeRow = size * 5 / 8;
            var left = size / 4;
            var right = size - size / 4 - 2;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var inRow = y == eyeRow || y == eyeRow + 1;
                    var inColumn = x == left || x == left + 1 || x == right || x == right + 1;
                    pixels[y * size + x] = inRow && inColumn ? eye : body;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildSlash(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radius = size * 0.5f;
            var cosHalf = Mathf.Cos(SlashHalfAngle * Mathf.Deg2Rad);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var reach = distance / radius;
                    var alpha = 0f;
                    if (distance > 0f && reach >= SlashHole && reach <= 1f)
                    {
                        var cos = dx / distance;
                        if (cos >= cosHalf)
                        {
                            var across = (reach - SlashHole) / (1f - SlashHole);
                            var edge = Mathf.Clamp01((cos - cosHalf) / (1f - cosHalf) * 3f);
                            alpha = across * edge;
                        }
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildArrow(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var baseX = size * 0.15f;
            var tipX = size - 1f;
            var halfBase = size * 0.42f;
            var clear = new Color32(0, 0, 0, 0);
            var white = new Color32(255, 255, 255, 255);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var reach = (tipX - x) / (tipX - baseX) * halfBase;
                    pixels[y * size + x] = x >= baseX && Mathf.Abs(y - center) <= reach ? white : clear;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
