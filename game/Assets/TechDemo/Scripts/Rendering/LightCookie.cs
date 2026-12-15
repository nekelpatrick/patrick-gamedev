using UnityEngine;

namespace TechDemo
{
    public sealed class LightCookie
    {
        private const float GapLow = 0.6f;
        private const float GapHigh = 0.84f;
        private const float GapLight = 0.4f;

        private readonly int _resolution;
        private readonly int _channels;
        private readonly byte[] _pixels;
        private readonly float[] _lit;
        private readonly byte[] _low;
        private readonly float[] _blend;
        private readonly float[] _gap;
        private readonly float[] _orderLow;
        private readonly float[] _orderHigh;
        private readonly float[] _shade;

        public LightCookie(string textureName, Quaternion lightRotation, bool color, int resolution, float margin, float variation, float edgeWidth, float ragged, float cloudScale, float gapScale, float gapReach, float revealJitter, int seed)
        {
            _resolution = Mathf.Clamp(resolution, 32, 1024);
            _channels = color ? 4 : 1;
            var count = _resolution * _resolution;
            _pixels = new byte[count * _channels];
            _lit = new float[count];
            _low = new byte[count];
            _blend = new float[count];
            _gap = new float[count];
            _orderLow = new float[count];
            _orderHigh = new float[count];
            _shade = new float[count];

            var right = lightRotation * Vector3.right;
            var up = lightRotation * Vector3.up;
            var forward = lightRotation * Vector3.forward;
            if (forward.y > -0.05f)
            {
                forward.y = -0.05f;
                forward.Normalize();
            }

            var halfWidth = WorldLayout.Width * 0.5f + margin;
            var south = WorldLayout.SouthZ - margin;
            var north = WorldLayout.NorthZ + margin;
            var minA = float.MaxValue;
            var maxA = float.MinValue;
            var minB = float.MaxValue;
            var maxB = float.MinValue;
            for (var corner = 0; corner < 4; corner++)
            {
                var point = new Vector3((corner & 1) == 0 ? -halfWidth : halfWidth, 0f, (corner & 2) == 0 ? south : north);
                var a = Vector3.Dot(point, right);
                var b = Vector3.Dot(point, up);
                minA = Mathf.Min(minA, a);
                maxA = Mathf.Max(maxA, a);
                minB = Mathf.Min(minB, b);
                maxB = Mathf.Max(maxB, b);
            }

            Size = new Vector2(Mathf.Max(1f, maxA - minA), Mathf.Max(1f, maxB - minB));
            Offset = new Vector2((minA + maxA) * 0.5f, (minB + maxB) * 0.5f);

            var reach = new float[WorldLayout.RegionCount];
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                reach[r] = RegionReach(r);
            }

            var edge = Mathf.Max(0.5f, edgeWidth);
            var scale = 1f / Mathf.Max(1f, cloudScale);
            var gapFrequency = 1f / Mathf.Max(1f, gapScale);
            var gapFar = Mathf.Max(edge, gapReach);
            var middle = (WorldLayout.WallZ(0) + WorldLayout.WallZ(WorldLayout.WallCount - 1)) * 0.5f;
            for (var j = 0; j < _resolution; j++)
            {
                var b = Offset.y + ((j + 0.5f) / _resolution - 0.5f) * Size.y;
                for (var i = 0; i < _resolution; i++)
                {
                    var a = Offset.x + ((i + 0.5f) / _resolution - 0.5f) * Size.x;
                    var onPlane = right * a + up * b;
                    var ground = onPlane + forward * (-onPlane.y / forward.y);
                    var index = j * _resolution + i;
                    var wobble = LightNoise.Fbm(ground.x * scale, ground.z * scale, seed, 3) - 0.5f;
                    var z = ground.z + wobble * 2f * ragged;
                    var wall = WorldLayout.WallCount > 1 && z > middle ? 1 : 0;
                    var across = z - WorldLayout.WallZ(wall);
                    var t = Mathf.Clamp01(across / edge + 0.5f);
                    _low[index] = (byte)wall;
                    _blend[index] = t * t * (3f - 2f * t);
                    var gapNoise = LightNoise.Fbm(ground.x * gapFrequency + 31.7f, ground.z * gapFrequency - 12.3f, seed + 307, 2);
                    var near = 1f - Smooth(edge * 0.5f, gapFar, Mathf.Abs(across));
                    _gap[index] = Smooth(GapLow, GapHigh, gapNoise) * near * GapLight;
                    var jitter = (LightNoise.Value(ground.x * scale * 1.9f, ground.z * scale * 1.9f, seed + 101) - 0.5f) * revealJitter;
                    _orderLow[index] = Order(ground, wall, reach[wall], jitter);
                    _orderHigh[index] = Order(ground, wall + 1, reach[Mathf.Min(wall + 1, WorldLayout.RegionCount - 1)], jitter);
                    var shade = LightNoise.Value(ground.x * scale * 0.6f, ground.z * scale * 0.6f, seed + 211) - 0.5f;
                    _shade[index] = Mathf.Max(0f, 1f + shade * 2f * variation);
                }
            }

            Texture = new Texture2D(_resolution, _resolution, color ? TextureFormat.RGBA32 : TextureFormat.R8, false, true);
            Texture.name = textureName;
            Texture.wrapMode = TextureWrapMode.Clamp;
            Texture.filterMode = FilterMode.Bilinear;
            Texture.anisoLevel = 0;
        }

        public Texture2D Texture { get; }

        public Vector2 Size { get; }

        public Vector2 Offset { get; }

        public void Reveal(float[] progress, float feather)
        {
            var f = Mathf.Max(0.001f, feather);
            var inverse = 1f / (2f * f);
            var last = progress.Length - 1;
            var count = _lit.Length;
            for (var i = 0; i < count; i++)
            {
                var low = _low[i];
                var high = low + 1 > last ? last : low + 1;
                var litLow = Lit(progress[low], _orderLow[i], f, inverse);
                var litHigh = Lit(progress[high], _orderHigh[i], f, inverse);
                var lit = litLow + (litHigh - litLow) * _blend[i];
                var gap = _gap[i] * (litLow > litHigh ? litLow : litHigh);
                _lit[i] = gap > lit ? gap : lit;
            }
        }

        public void Paint(Color taken)
        {
            var count = _lit.Length;
            if (_channels == 1)
            {
                var level = Mathf.Clamp01(taken.r);
                for (var i = 0; i < count; i++)
                {
                    _pixels[i] = Byte(level * _shade[i], _lit[i]);
                }
            }
            else
            {
                var red = Mathf.Clamp01(taken.r);
                var green = Mathf.Clamp01(taken.g);
                var blue = Mathf.Clamp01(taken.b);
                for (var i = 0; i < count; i++)
                {
                    var shade = _shade[i];
                    var lit = _lit[i];
                    var p = i * 4;
                    _pixels[p] = Byte(red * shade, lit);
                    _pixels[p + 1] = Byte(green * shade, lit);
                    _pixels[p + 2] = Byte(blue * shade, lit);
                    _pixels[p + 3] = 255;
                }
            }

            Texture.SetPixelData(_pixels, 0);
            Texture.Apply(false, false);
        }

        public void Release()
        {
            if (Texture == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(Texture);
            }
            else
            {
                Object.DestroyImmediate(Texture);
            }
        }

        private static byte Byte(float dark, float lit)
        {
            if (dark > 1f)
            {
                dark = 1f;
            }

            var value = dark + (1f - dark) * lit;
            return (byte)(value * 255f + 0.5f);
        }

        private static float Lit(float progress, float order, float feather, float inverse)
        {
            var x = (progress - order + feather) * inverse;
            if (x <= 0f)
            {
                return 0f;
            }

            if (x >= 1f)
            {
                return 1f;
            }

            return x * x * (3f - 2f * x);
        }

        private static float Smooth(float from, float to, float value)
        {
            var t = Mathf.Clamp01((value - from) / Mathf.Max(0.0001f, to - from));
            return t * t * (3f - 2f * t);
        }

        private static float Order(Vector3 ground, int region, float reach, float jitter)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var dx = ground.x - mouth.x;
            var dz = ground.z - mouth.z;
            var distance = Mathf.Sqrt(dx * dx + dz * dz);
            return Mathf.Clamp01(distance / Mathf.Max(1f, reach) + jitter);
        }

        private static float RegionReach(int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var half = WorldLayout.Width * 0.5f;
            var reach = 0f;
            for (var corner = 0; corner < 4; corner++)
            {
                var x = (corner & 1) == 0 ? -half : half;
                var z = (corner & 2) == 0 ? WorldLayout.RegionMinZ(region) : WorldLayout.RegionMaxZ(region);
                var dx = x - mouth.x;
                var dz = z - mouth.z;
                reach = Mathf.Max(reach, Mathf.Sqrt(dx * dx + dz * dz));
            }

            return reach;
        }
    }
}
