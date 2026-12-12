using UnityEngine;

namespace TechDemo
{
    public sealed class RustGrid
    {
        public const int MaxMouths = 16;
        public const int MaxRings = 4;
        public const int MaxFlakes = 4;
        public const int Channels = 4;
        public const byte SolidValue = 64;

        private const byte Growing = 1;
        private const byte Protected = 2;
        private const byte Healing = 4;
        private const float RingFadeIn = 0.12f;
        private const float RingFadeOut = 0.8f;
        private const float RingJitter = 0.6f;
        private const float SupportStart = 0.24f;
        private const float SupportFull = 0.75f;
        private const float DiagonalSupport = 0.7f;
        private const float GrassBand = 2.4f;
        private const float RustRamp = 1.7f;
        private const float ThickReach = 16f;
        private const float ThinDepth = 0.42f;
        private const float ThinScale = 0.06f;
        private const int HotBurn = 255;
        private const int WarmBurn = 200;
        private const int CoolBurn = 96;
        private const int GreenBelow = 150;
        private const int FlakeSeed = 911;

        private readonly RustGrowthSettings _settings;
        private readonly int _width;
        private readonly int _height;
        private readonly int _cellCount;
        private readonly float _cellSize;
        private readonly float _minX;
        private readonly float _minZ;
        private readonly byte[] _pixels;
        private readonly byte[] _base;
        private readonly byte[] _lifeTarget;
        private readonly byte[] _flags;
        private readonly float[] _value;
        private readonly float[] _start;
        private readonly float[] _speed;
        private readonly int[] _grow;
        private readonly int[] _heal;
        private readonly int[] _rowRegion;
        private readonly int[] _regionCells;
        private readonly int[] _regionRust;
        private readonly int[] _regionMouths;
        private readonly bool[] _regionCleansed;
        private readonly RustGridMouth[] _mouths;
        private readonly RustGridRing[] _rings;
        private readonly Vector3[] _flakes;
        private int _growCount;
        private int _healCount;
        private int _rustCells;
        private int _flakeCount;
        private int _flakeCandidates;
        private float _burnCarry;
        private float _fastCarry;
        private float _greenCarry;
        private float _time;

        public RustGrid(Bounds area, int resolution, RustGrowthSettings settings)
        {
            _settings = settings;
            _width = Mathf.Max(8, resolution);
            _cellSize = Mathf.Max(0.01f, area.size.x) / _width;
            _height = Mathf.Max(8, Mathf.RoundToInt(area.size.z / _cellSize));
            _cellCount = _width * _height;
            _minX = area.center.x - _width * _cellSize * 0.5f;
            _minZ = area.center.z - _height * _cellSize * 0.5f;
            _pixels = new byte[_cellCount * Channels];
            _base = new byte[_cellCount];
            _lifeTarget = new byte[_cellCount];
            _flags = new byte[_cellCount];
            _value = new float[_cellCount];
            _start = new float[_cellCount];
            _speed = new float[_cellCount];
            _grow = new int[_cellCount];
            _heal = new int[_cellCount];
            _rowRegion = new int[_height];
            _regionCells = new int[WorldLayout.RegionCount];
            _regionRust = new int[WorldLayout.RegionCount];
            _regionMouths = new int[WorldLayout.RegionCount];
            _regionCleansed = new bool[WorldLayout.RegionCount];
            for (int z = 0; z < _height; z++)
            {
                int region = WorldLayout.RegionAt(new Vector3(0f, 0f, _minZ + (z + 0.5f) * _cellSize));
                _rowRegion[z] = region;
                _regionCells[region] += _width;
            }
            _mouths = new RustGridMouth[MaxMouths];
            for (int i = 0; i < MaxMouths; i++)
            {
                _mouths[i] = new RustGridMouth();
            }
            _rings = new RustGridRing[MaxRings];
            for (int i = 0; i < MaxRings; i++)
            {
                _rings[i] = new RustGridRing();
            }
            _flakes = new Vector3[MaxFlakes];
        }

        public int Width => _width;

        public int Height => _height;

        public float CellSize => _cellSize;

        public float MinX => _minX;

        public float MinZ => _minZ;

        public byte[] Pixels => _pixels;

        public bool Dirty { get; private set; } = true;

        public float Coverage => (float)_rustCells / _cellCount;

        public int FlakeCount => _flakeCount;

        public int GrowingCount => _growCount;

        public int HealingCount => _healCount;

        public int ActiveMouthCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < MaxMouths; i++)
                {
                    if (_mouths[i].Active)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public static float RegionReach(int region, float x, float z)
        {
            float half = WorldLayout.Width * 0.5f;
            float minZ = WorldLayout.RegionMinZ(region);
            float maxZ = WorldLayout.RegionMaxZ(region);
            float dx = Mathf.Max(Mathf.Abs(x - half), Mathf.Abs(x + half));
            float dz = Mathf.Max(Mathf.Abs(z - minZ), Mathf.Abs(z - maxZ));
            return Mathf.Sqrt(dx * dx + dz * dz) + RingJitter + 0.5f;
        }

        public static float FrontRadius(float radius, float seconds, float elapsed)
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.15f, seconds));
            return radius * (1f - (1f - t) * (1f - t));
        }

        public float RegionCoverage(int region)
        {
            region = Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1);
            return _regionCells[region] > 0 ? (float)_regionRust[region] / _regionCells[region] : 0f;
        }

        public bool IsRegionCleansed(int region)
        {
            return _regionCleansed[Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1)];
        }

        public bool IsRegionAlive(int region)
        {
            region = Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1);
            return !_regionCleansed[region] && _regionMouths[region] > 0;
        }

        public bool Inside(float x, float z)
        {
            return x >= _minX && z >= _minZ && x < _minX + _width * _cellSize && z < _minZ + _height * _cellSize;
        }

        public int CellIndex(float x, float z)
        {
            int cx = Mathf.Clamp((int)((x - _minX) / _cellSize), 0, _width - 1);
            int cz = Mathf.Clamp((int)((z - _minZ) / _cellSize), 0, _height - 1);
            return cz * _width + cx;
        }

        public byte RustByte(int cell)
        {
            return _pixels[cell * Channels];
        }

        public byte BurnByte(int cell)
        {
            return _pixels[cell * Channels + 1];
        }

        public byte LifeByte(int cell)
        {
            return _pixels[cell * Channels + 2];
        }

        public byte YouthByte(int cell)
        {
            return _pixels[cell * Channels + 3];
        }

        public Vector3 Flake(int index)
        {
            return _flakes[index];
        }

        public void ClearFlakes()
        {
            _flakeCount = 0;
            _flakeCandidates = 0;
        }

        public void ClearDirty()
        {
            Dirty = false;
        }

        public float Sample(float x, float z)
        {
            float gx = (x - _minX) / _cellSize - 0.5f;
            float gz = (z - _minZ) / _cellSize - 0.5f;
            if (gx < -1f || gz < -1f || gx > _width || gz > _height)
            {
                return 0f;
            }
            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            float fx = gx - x0;
            float fz = gz - z0;
            int xa = Mathf.Clamp(x0, 0, _width - 1);
            int xb = Mathf.Clamp(x0 + 1, 0, _width - 1);
            int za = Mathf.Clamp(z0, 0, _height - 1);
            int zb = Mathf.Clamp(z0 + 1, 0, _height - 1);
            float a = _pixels[(za * _width + xa) * Channels];
            float b = _pixels[(za * _width + xb) * Channels];
            float c = _pixels[(zb * _width + xa) * Channels];
            float d = _pixels[(zb * _width + xb) * Channels];
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz) / 255f;
        }

        public void Take(Vector2 camp, float campRadius)
        {
            int seed = _settings.Seed;
            float grassEdge = campRadius - GrassBand;
            float rampEnd = campRadius + RustRamp;
            for (int z = 0; z < _height; z++)
            {
                float wz = _minZ + (z + 0.5f) * _cellSize;
                for (int x = 0; x < _width; x++)
                {
                    float wx = _minX + (x + 0.5f) * _cellSize;
                    int cell = z * _width + x;
                    float cover = Crust(wx, wz, seed);
                    byte life = 0;
                    float dcx = wx - camp.x;
                    float dcz = wz - camp.y;
                    float campDistance = Mathf.Sqrt(dcx * dcx + dcz * dcz);
                    if (campDistance < rampEnd + 1f)
                    {
                        float wobble = (GroundNoise.Fbm(wx * 0.45f, wz * 0.45f, seed + 7) - 0.5f) * 1.1f;
                        float grass = 1f - GroundNoise.Smooth(grassEdge - 0.7f, grassEdge + 0.7f, campDistance + wobble);
                        life = (byte)(grass * 255f + 0.5f);
                        if (campDistance < campRadius)
                        {
                            _flags[cell] |= Protected;
                            cover = 0f;
                        }
                        else
                        {
                            cover *= GroundNoise.Smooth(campRadius, rampEnd, campDistance + wobble * 0.5f);
                        }
                    }
                    byte rust = (byte)(cover * 255f + 0.5f);
                    _base[cell] = rust;
                    _lifeTarget[cell] = life;
                    _pixels[cell * Channels + 2] = life;
                    SetRust(cell, rust);
                }
            }
            Dirty = true;
        }

        public static float Crust(float x, float z, int seed)
        {
            float near = 0f;
            for (int i = 0; i < WorldLayout.RegionCount; i++)
            {
                Vector3 mouth = WorldLayout.MouthPosition(i);
                float dx = x - mouth.x;
                float dz = z - mouth.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz) - WorldLayout.MouthRadius(i);
                float close = 1f - GroundNoise.Smooth(ThickReach * 0.35f, ThickReach, distance);
                if (close > near)
                {
                    near = close;
                }
            }
            float field = GroundNoise.Fbm(x * ThinScale, z * ThinScale, seed + 3);
            float thin = GroundNoise.Smooth(0.42f, 0.7f, field) * (1f - near);
            return 1f - ThinDepth * thin;
        }

        public int AddMouth(float x, float z, float radius)
        {
            int slot = -1;
            for (int i = 0; i < MaxMouths; i++)
            {
                var existing = _mouths[i];
                if (existing.Active)
                {
                    float dx = existing.X - x;
                    float dz = existing.Z - z;
                    if (dx * dx + dz * dz < 2.25f)
                    {
                        return i;
                    }
                }
                else if (slot < 0)
                {
                    slot = i;
                }
            }
            if (slot < 0)
            {
                return -1;
            }
            var mouth = _mouths[slot];
            mouth.Active = true;
            mouth.X = x;
            mouth.Z = z;
            mouth.Radius = Mathf.Clamp(radius, 0f, 12f);
            mouth.Region = WorldLayout.RegionAt(new Vector3(x, 0f, z));
            _regionMouths[mouth.Region]++;
            return slot;
        }

        public bool RemoveMouth(float x, float z)
        {
            int best = -1;
            float bestDistance = 64f;
            for (int i = 0; i < MaxMouths; i++)
            {
                var mouth = _mouths[i];
                if (!mouth.Active)
                {
                    continue;
                }
                float dx = mouth.X - x;
                float dz = mouth.Z - z;
                float distance = dx * dx + dz * dz;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            if (best < 0)
            {
                return false;
            }
            _mouths[best].Active = false;
            _regionMouths[_mouths[best].Region]--;
            return true;
        }

        public void Cleanse(float x, float z, float radius, float seconds)
        {
            StartRing(x, z, radius, seconds, -1e5f, 1e5f, false);
        }

        public void CleanseRegion(int region, float x, float z, float seconds)
        {
            region = Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1);
            _regionCleansed[region] = true;
            float minZ = region == 0 ? -1e5f : WorldLayout.RegionMinZ(region);
            float maxZ = region == WorldLayout.RegionCount - 1 ? 1e5f : WorldLayout.RegionMaxZ(region);
            StartRing(x, z, RegionReach(region, x, z), seconds, minZ, maxZ, true);
        }

        public void BurnPatch(float x, float z, float radius)
        {
            radius = Mathf.Clamp(radius, 0.2f, 30f);
            float reach = radius * 1.2f + _cellSize;
            int x0 = Mathf.Clamp((int)((x - reach - _minX) / _cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp((int)((x + reach - _minX) / _cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp((int)((z - reach - _minZ) / _cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp((int)((z + reach - _minZ) / _cellSize), 0, _height - 1);
            if (x + reach < _minX || z + reach < _minZ || x - reach > _minX + _width * _cellSize || z - reach > _minZ + _height * _cellSize)
            {
                return;
            }
            int seed = _settings.Seed;
            for (int cz = z0; cz <= z1; cz++)
            {
                float wz = _minZ + (cz + 0.5f) * _cellSize;
                float dz = wz - z;
                for (int cx = x0; cx <= x1; cx++)
                {
                    float wx = _minX + (cx + 0.5f) * _cellSize;
                    float dx = wx - x;
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);
                    float edge = radius * (0.8f + 0.4f * GroundNoise.Value(wx * 0.9f, wz * 0.9f, seed + 53));
                    if (distance >= edge)
                    {
                        continue;
                    }
                    int cell = cz * _width + cx;
                    int index = cell * Channels;
                    float t = distance / edge;
                    int heat = (int)(HotBurn * (1f - 0.3f * t * t));
                    if (heat > _pixels[index + 1])
                    {
                        _pixels[index + 1] = (byte)heat;
                    }
                    if (_pixels[index] >= SolidValue)
                    {
                        AddFlakeCandidate(cx, cz, wx, wz);
                    }
                    SetRust(cell, 0);
                    _value[cell] = 0f;
                    _pixels[index + 2] = 0;
                    _pixels[index + 3] = 0;
                    MarkHeal(cell);
                    if (!_regionCleansed[_rowRegion[cz]] && (_flags[cell] & Protected) == 0)
                    {
                        ScheduleRegrowth(cell, cx, cz, wx, wz);
                    }
                }
            }
            Dirty = true;
        }

        public void AdvanceRings(float deltaTime)
        {
            for (int i = 0; i < MaxRings; i++)
            {
                var ring = _rings[i];
                if (!ring.Active)
                {
                    continue;
                }
                ring.Elapsed += deltaTime;
                if (ring.Elapsed >= ring.Seconds + RingFadeOut)
                {
                    FinishRing(ring);
                    ring.Active = false;
                }
            }
        }

        public float RingVisual(int index, out Vector4 ring, out Vector2 clip)
        {
            var source = _rings[index];
            if (!source.Active)
            {
                ring = new Vector4(0f, 0f, 0f, 1f);
                clip = new Vector2(-1e5f, 1e5f);
                return 0f;
            }
            ring = new Vector4(source.X, source.Z, FrontRadius(source.Radius, source.Seconds, source.Elapsed), source.Width);
            clip = new Vector2(source.MinZ, source.MaxZ);
            float strength = Mathf.Clamp01(source.Elapsed / RingFadeIn);
            if (source.Elapsed > source.Seconds)
            {
                strength *= 1f - Mathf.Clamp01((source.Elapsed - source.Seconds) / RingFadeOut);
            }
            return strength;
        }

        public void Tick(float deltaTime, float time)
        {
            _time = time;
            ProcessRings();
            ProcessGrow(deltaTime);
            ProcessHeal(deltaTime);
        }

        private float LaneSpeed(float wx, float wz, int x, int z)
        {
            int seed = _settings.Seed;
            float warpX = (GroundNoise.Fbm(wx * 0.19f, wz * 0.19f, seed + 11) - 0.5f) * 3.6f;
            float warpZ = (GroundNoise.Fbm(wx * 0.19f + 31.7f, wz * 0.19f + 12.3f, seed + 13) - 0.5f) * 3.6f;
            float noise = GroundNoise.Value((wx + warpX) * 0.62f, (wz + warpZ) * 0.62f, seed + 17);
            float ridge = 1f - Mathf.Abs(noise * 2f - 1f);
            float lane = GroundNoise.Smooth(0.8f, 0.96f, ridge);
            float jitter = 0.8f + 0.4f * GroundNoise.Hash01(x, z, seed + 19);
            return (_settings.FieldSpeed + (_settings.LaneSpeed - _settings.FieldSpeed) * lane) * jitter;
        }

        private void ScheduleRegrowth(int cell, int x, int z, float wx, float wz)
        {
            _start[cell] = _time + _settings.RegrowDelay * (0.7f + 0.6f * GroundNoise.Hash01(x, z, 29));
            if ((_flags[cell] & Growing) != 0 || _growCount >= _grow.Length)
            {
                return;
            }
            _flags[cell] |= Growing;
            _speed[cell] = LaneSpeed(wx, wz, x, z);
            _grow[_growCount++] = cell;
        }

        private void StartRing(float x, float z, float radius, float seconds, float minZ, float maxZ, bool purify)
        {
            RustGridRing ring = null;
            float oldest = -1f;
            for (int i = 0; i < MaxRings; i++)
            {
                var candidate = _rings[i];
                if (!candidate.Active)
                {
                    ring = candidate;
                    break;
                }
                float progress = candidate.Elapsed / candidate.Seconds;
                if (progress > oldest)
                {
                    oldest = progress;
                    ring = candidate;
                }
            }
            if (ring.Active)
            {
                FinishRing(ring);
            }
            ring.Active = true;
            ring.X = x;
            ring.Z = z;
            ring.Radius = Mathf.Clamp(radius, 0.5f, 120f);
            ring.Seconds = Mathf.Max(0.15f, seconds);
            ring.Elapsed = 0f;
            ring.Width = Mathf.Clamp(ring.Radius * 0.06f, 0.7f, 3f);
            ring.ClearedRadius = -1f;
            ring.MinZ = minZ;
            ring.MaxZ = maxZ;
            ring.Purify = purify;
        }

        private void ProcessRings()
        {
            for (int i = 0; i < MaxRings; i++)
            {
                var ring = _rings[i];
                if (!ring.Active)
                {
                    continue;
                }
                float t = Mathf.Clamp01(ring.Elapsed / ring.Seconds);
                float target = t >= 1f ? ring.Radius + RingJitter : FrontRadius(ring.Radius, ring.Seconds, ring.Elapsed) - ring.Width * 0.25f;
                if (target > ring.ClearedRadius)
                {
                    ClearAnnulus(ring, ring.ClearedRadius, target);
                    ring.ClearedRadius = target;
                }
            }
        }

        private void FinishRing(RustGridRing ring)
        {
            float target = ring.Radius + RingJitter;
            if (target > ring.ClearedRadius)
            {
                ClearAnnulus(ring, ring.ClearedRadius, target);
                ring.ClearedRadius = target;
            }
        }

        private void ClearAnnulus(RustGridRing ring, float inner, float outer)
        {
            float reach = outer + RingJitter;
            float core = Mathf.Max(0f, inner - RingJitter);
            float low = Mathf.Max(ring.Z - reach, ring.MinZ);
            float high = Mathf.Min(ring.Z + reach, ring.MaxZ);
            float gridMaxZ = _minZ + _height * _cellSize;
            if (high < _minZ || low > gridMaxZ)
            {
                return;
            }
            int z0 = Mathf.Clamp((int)((low - _minZ) / _cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp((int)((high - _minZ) / _cellSize), 0, _height - 1);
            for (int z = z0; z <= z1; z++)
            {
                float wz = _minZ + (z + 0.5f) * _cellSize;
                if (wz < ring.MinZ || wz >= ring.MaxZ)
                {
                    continue;
                }
                float dz = wz - ring.Z;
                float squared = dz * dz;
                float outerSquared = reach * reach - squared;
                if (outerSquared < 0f)
                {
                    continue;
                }
                float span = Mathf.Sqrt(outerSquared);
                float coreSquared = core * core - squared;
                bool hollow = coreSquared > 0f;
                float coreSpan = hollow ? Mathf.Sqrt(coreSquared) : 0f;
                ClearSpan(ring, z, wz, dz, inner, outer, ring.X - span, hollow ? ring.X - coreSpan : ring.X + span);
                if (hollow)
                {
                    ClearSpan(ring, z, wz, dz, inner, outer, ring.X + coreSpan, ring.X + span);
                }
            }
        }

        private void ClearSpan(RustGridRing ring, int z, float wz, float dz, float inner, float outer, float fromX, float toX)
        {
            float gridMaxX = _minX + _width * _cellSize;
            if (toX < _minX || fromX > gridMaxX)
            {
                return;
            }
            int x0 = Mathf.Clamp((int)((fromX - _minX) / _cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp((int)((toX - _minX) / _cellSize), 0, _width - 1);
            for (int x = x0; x <= x1; x++)
            {
                float wx = _minX + (x + 0.5f) * _cellSize;
                float dx = wx - ring.X;
                float distance = Mathf.Sqrt(dx * dx + dz * dz) + (GroundNoise.Hash01(x, z, 17) - 0.5f) * RingJitter;
                if (distance <= inner || distance > outer)
                {
                    continue;
                }
                ClearCell(z * _width + x, x, z, wx, wz, ring.Purify);
            }
        }

        private void ClearCell(int cell, int x, int z, float wx, float wz, bool purify)
        {
            int index = cell * Channels;
            int rust = _pixels[index];
            int life = _pixels[index + 2];
            int burn = rust >= SolidValue ? HotBurn : (rust > 0 ? WarmBurn : (life > GreenBelow ? 0 : CoolBurn));
            if (burn > _pixels[index + 1])
            {
                _pixels[index + 1] = (byte)burn;
                Dirty = true;
            }
            if (rust >= SolidValue)
            {
                AddFlakeCandidate(x, z, wx, wz);
            }
            if (rust > 0)
            {
                SetRust(cell, 0);
            }
            _value[cell] = 0f;
            if (_pixels[index + 3] != 0)
            {
                _pixels[index + 3] = 0;
                Dirty = true;
            }
            if (purify || _regionCleansed[_rowRegion[z]])
            {
                _lifeTarget[cell] = 255;
                _flags[cell] = (byte)(_flags[cell] & ~Growing);
            }
            else if ((_flags[cell] & Protected) == 0)
            {
                ScheduleRegrowth(cell, x, z, wx, wz);
            }
            MarkHeal(cell);
        }

        private void ProcessGrow(float deltaTime)
        {
            float rate = deltaTime * 255f / Mathf.Max(0.2f, _settings.GrowSeconds);
            int youthStep = Mathf.Max(1, (int)(deltaTime * 255f / Mathf.Max(0.2f, _settings.YouthSeconds)));
            float supportSpan = 1f / (SupportFull - SupportStart);
            for (int i = _growCount - 1; i >= 0; i--)
            {
                int cell = _grow[i];
                int z = cell / _width;
                int region = _rowRegion[z];
                if (_regionCleansed[region] || (_flags[cell] & Growing) == 0)
                {
                    _flags[cell] = (byte)(_flags[cell] & ~Growing);
                    RemoveGrowAt(i);
                    continue;
                }
                if (_regionMouths[region] <= 0 || _time < _start[cell])
                {
                    continue;
                }
                int index = cell * Channels;
                float target = _base[cell];
                float value = _value[cell];
                if (value >= target)
                {
                    int youth = _pixels[index + 3] - youthStep;
                    if (youth <= 0)
                    {
                        _pixels[index + 3] = 0;
                        _flags[cell] = (byte)(_flags[cell] & ~Growing);
                        RemoveGrowAt(i);
                    }
                    else
                    {
                        _pixels[index + 3] = (byte)youth;
                    }
                    Dirty = true;
                    continue;
                }
                int x = cell - z * _width;
                float support = (Support(cell, x, z) - SupportStart) * supportSpan;
                if (support <= 0f)
                {
                    continue;
                }
                if (support > 1f)
                {
                    support = 1f;
                }
                value += rate * _speed[cell] * support;
                if (value > target)
                {
                    value = target;
                }
                _value[cell] = value;
                SetRust(cell, (byte)value);
                _pixels[index + 3] = 255;
                Dirty = true;
            }
        }

        private float Support(int cell, int x, int z)
        {
            int best = 0;
            bool left = x > 0;
            bool right = x < _width - 1;
            bool down = z > 0;
            bool up = z < _height - 1;
            if (left)
            {
                best = Mathf.Max(best, _pixels[(cell - 1) * Channels]);
            }
            if (right)
            {
                best = Mathf.Max(best, _pixels[(cell + 1) * Channels]);
            }
            if (down)
            {
                best = Mathf.Max(best, _pixels[(cell - _width) * Channels]);
            }
            if (up)
            {
                best = Mathf.Max(best, _pixels[(cell + _width) * Channels]);
            }
            float diagonal = 0f;
            if (left && down)
            {
                diagonal = Mathf.Max(diagonal, _pixels[(cell - _width - 1) * Channels]);
            }
            if (right && down)
            {
                diagonal = Mathf.Max(diagonal, _pixels[(cell - _width + 1) * Channels]);
            }
            if (left && up)
            {
                diagonal = Mathf.Max(diagonal, _pixels[(cell + _width - 1) * Channels]);
            }
            if (right && up)
            {
                diagonal = Mathf.Max(diagonal, _pixels[(cell + _width + 1) * Channels]);
            }
            return Mathf.Max(best, diagonal * DiagonalSupport) / 255f;
        }

        private void ProcessHeal(float deltaTime)
        {
            if (_healCount == 0)
            {
                return;
            }
            _burnCarry += deltaTime * 255f / Mathf.Max(0.5f, _settings.BurnSeconds);
            _fastCarry += deltaTime * 255f / Mathf.Max(0.5f, _settings.CleanseBurnSeconds);
            _greenCarry += deltaTime * 255f / Mathf.Max(0.2f, _settings.GreenSeconds);
            int slow = (int)_burnCarry;
            int fast = (int)_fastCarry;
            int green = (int)_greenCarry;
            _burnCarry -= slow;
            _fastCarry -= fast;
            _greenCarry -= green;
            if (slow <= 0 && fast <= 0 && green <= 0)
            {
                return;
            }
            for (int i = _healCount - 1; i >= 0; i--)
            {
                int cell = _heal[i];
                int z = cell / _width;
                int index = cell * Channels;
                int burn = _pixels[index + 1];
                if (burn > 0)
                {
                    int cool = _regionCleansed[_rowRegion[z]] ? fast : slow;
                    if (cool > 0)
                    {
                        burn = burn > cool ? burn - cool : 0;
                        _pixels[index + 1] = (byte)burn;
                    }
                }
                int life = _pixels[index + 2];
                int target = _lifeTarget[cell];
                if (life != target && burn < GreenBelow && green > 0)
                {
                    int x = cell - z * _width;
                    int amount = Mathf.Max(1, (int)(green * (0.45f + 1.1f * GroundNoise.Hash01(x, z, 71))));
                    life = life < target ? Mathf.Min(target, life + amount) : Mathf.Max(target, life - amount);
                    _pixels[index + 2] = (byte)life;
                }
                if (burn == 0 && life == target)
                {
                    _flags[cell] = (byte)(_flags[cell] & ~Healing);
                    _healCount--;
                    _heal[i] = _heal[_healCount];
                }
            }
            Dirty = true;
        }

        private void MarkHeal(int cell)
        {
            if ((_flags[cell] & Healing) != 0 || _healCount >= _heal.Length)
            {
                return;
            }
            _flags[cell] |= Healing;
            _heal[_healCount++] = cell;
        }

        private void AddFlakeCandidate(int x, int z, float wx, float wz)
        {
            if (GroundNoise.Hash01(x, z, FlakeSeed) > 0.2f)
            {
                return;
            }
            _flakeCandidates++;
            var point = new Vector3(wx, 0f, wz);
            if (_flakeCount < MaxFlakes)
            {
                _flakes[_flakeCount++] = point;
                return;
            }
            int slot = (int)(GroundNoise.Hash01(x, z, _flakeCandidates) * _flakeCandidates);
            if (slot < MaxFlakes)
            {
                _flakes[slot] = point;
            }
        }

        private void RemoveGrowAt(int index)
        {
            _growCount--;
            _grow[index] = _grow[_growCount];
        }

        private void SetRust(int cell, byte value)
        {
            int index = cell * Channels;
            byte old = _pixels[index];
            if (old == value)
            {
                return;
            }
            if (old < SolidValue && value >= SolidValue)
            {
                _rustCells++;
                _regionRust[_rowRegion[cell / _width]]++;
            }
            else if (old >= SolidValue && value < SolidValue)
            {
                _rustCells--;
                _regionRust[_rowRegion[cell / _width]]--;
            }
            _pixels[index] = value;
            Dirty = true;
        }
    }
}
