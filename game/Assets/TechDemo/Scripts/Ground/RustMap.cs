using UnityEngine;

namespace TechDemo
{
    internal sealed class RustMap
    {
        private const int Samples = 4;
        private static readonly Color32 ThinRust = new Color32(40, 25, 20, 255);
        private static readonly Color32 ThickRust = new Color32(56, 29, 20, 255);
        private static readonly Color32 Ember = new Color32(128, 42, 14, 255);
        private static readonly Color32 DeadEarth = new Color32(46, 40, 34, 255);
        private static readonly Color32 Grass = new Color32(164, 172, 98, 255);
        private static readonly Color32 Camp = new Color32(226, 172, 74, 255);
        private static readonly Color32 Wall = new Color32(14, 11, 10, 255);

        private readonly Texture2D _texture;
        private readonly byte[] _rgba;
        private readonly int _width;
        private readonly int _height;
        private readonly int _count;
        private readonly float _minZ;
        private readonly float _step;
        private readonly int[] _cells;
        private readonly float[] _heart;
        private readonly float[] _camp;
        private readonly float[] _shade;
        private readonly bool[] _wallClosed;

        public RustMap(RustGrid grid, float pixelsPerMeter, int seed)
        {
            float metersX = grid.Width * grid.CellSize;
            float metersZ = grid.Height * grid.CellSize;
            _step = 1f / Mathf.Max(0.25f, pixelsPerMeter);
            _width = Mathf.Max(8, Mathf.RoundToInt(metersX / _step));
            _height = Mathf.Max(8, Mathf.RoundToInt(metersZ / _step));
            _count = _width * _height;
            _minZ = grid.MinZ;
            _rgba = new byte[_count * 4];
            _cells = new int[_count * Samples];
            _heart = new float[_count * WorldLayout.RegionCount];
            _camp = new float[_count];
            _shade = new float[_count];
            _wallClosed = new bool[WorldLayout.WallCount];
            float quarter = _step * 0.25f;
            float campRadius = WorldLayout.CampRadius;
            for (int py = 0; py < _height; py++)
            {
                float wz = grid.MinZ + (py + 0.5f) * _step;
                for (int px = 0; px < _width; px++)
                {
                    float wx = grid.MinX + (px + 0.5f) * _step;
                    int index = py * _width + px;
                    for (int s = 0; s < Samples; s++)
                    {
                        float sx = wx + ((s & 1) == 0 ? -quarter : quarter);
                        float sz = wz + ((s & 2) == 0 ? -quarter : quarter);
                        _cells[index * Samples + s] = grid.CellIndex(sx, sz) * RustGrid.Channels;
                    }
                    for (int m = 0; m < WorldLayout.RegionCount; m++)
                    {
                        Vector3 mouth = WorldLayout.MouthPosition(m);
                        float dx = wx - mouth.x;
                        float dz = wz - mouth.z;
                        float t = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dz * dz) / (WorldLayout.MouthRadius(m) + 9f));
                        _heart[index * WorldLayout.RegionCount + m] = t * t * 0.9f;
                    }
                    float cx = wx - WorldLayout.Camp.x;
                    float cz = wz - WorldLayout.Camp.z;
                    float campDistance = Mathf.Sqrt(cx * cx + cz * cz);
                    _camp[index] = campDistance < campRadius ? 1f - Mathf.Clamp01((campDistance - (campRadius - 2.5f)) / 2.5f) * 0.6f : 0f;
                    _shade[index] = 0.8f + 0.4f * GroundNoise.Fbm(wx * 0.09f, wz * 0.09f, seed);
                }
            }
            _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false, false);
            _texture.name = "RustMap";
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.filterMode = FilterMode.Bilinear;
            _texture.anisoLevel = 0;
        }

        public Texture2D Texture => _texture;

        public bool WallClosed(int wall)
        {
            return _wallClosed[wall];
        }

        public void SetWall(int wall, bool closed)
        {
            _wallClosed[wall] = closed;
        }

        public void Refresh(RustGrid grid, float[] mouthGlow)
        {
            byte[] cells = grid.Pixels;
            int regions = WorldLayout.RegionCount;
            for (int i = 0; i < _count; i++)
            {
                int rust = 0;
                int burn = 0;
                int life = 0;
                int first = i * Samples;
                for (int s = 0; s < Samples; s++)
                {
                    int cell = _cells[first + s];
                    rust += cells[cell];
                    burn += cells[cell + 1];
                    life += cells[cell + 2];
                }
                float r = rust / 1020f;
                float l = life / 1020f;
                float b = burn / 1020f;
                float heart = 0f;
                int heartIndex = i * regions;
                for (int m = 0; m < regions; m++)
                {
                    float value = _heart[heartIndex + m] * mouthGlow[m];
                    if (value > heart)
                    {
                        heart = value;
                    }
                }
                Color32 ground = Color32.Lerp(DeadEarth, Grass, Mathf.Clamp01((l - 0.25f) * 2f));
                ground = Color32.Lerp(ground, Wall, b * 0.45f);
                Color32 crust = Color32.Lerp(ThinRust, ThickRust, Mathf.Clamp01((r - 0.45f) * 2.2f));
                float shade = _shade[i];
                crust.r = (byte)Mathf.Min(255f, crust.r * shade);
                crust.g = (byte)Mathf.Min(255f, crust.g * shade);
                crust.b = (byte)Mathf.Min(255f, crust.b * shade);
                crust = Color32.Lerp(crust, Ember, heart);
                Color32 color = Color32.Lerp(ground, crust, Mathf.Clamp01((r - 0.12f) * 3.5f));
                float camp = _camp[i];
                if (camp > 0f)
                {
                    color = Color32.Lerp(color, Camp, camp);
                }
                int index = i * 4;
                _rgba[index] = color.r;
                _rgba[index + 1] = color.g;
                _rgba[index + 2] = color.b;
                _rgba[index + 3] = 255;
            }
            for (int w = 0; w < _wallClosed.Length; w++)
            {
                if (_wallClosed[w])
                {
                    DrawWall(WorldLayout.WallZ(w));
                }
            }
            _texture.SetPixelData(_rgba, 0);
            _texture.Apply(false, false);
        }

        public void Release()
        {
            if (_texture != null)
            {
                Object.Destroy(_texture);
            }
        }

        private void DrawWall(float z)
        {
            int center = Mathf.FloorToInt((z - _minZ) / _step);
            for (int py = center - 1; py <= center; py++)
            {
                if (py < 0 || py >= _height)
                {
                    continue;
                }
                int row = py * _width * 4;
                for (int px = 0; px < _width; px++)
                {
                    int index = row + px * 4;
                    _rgba[index] = Wall.r;
                    _rgba[index + 1] = Wall.g;
                    _rgba[index + 2] = Wall.b;
                    _rgba[index + 3] = 255;
                }
            }
        }
    }
}
