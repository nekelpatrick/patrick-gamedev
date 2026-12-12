using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class RustGrid
    {
        public const int MaxMouths = 16;
        public const int MaxRings = 4;
        public const int MaxFlakes = 4;
        public const byte HaloValue = 44;
        public const byte SolidValue = 77;
        public const byte EstablishedValue = 128;

        private const byte InFrontier = 1;
        private const byte InRamp = 2;
        private const float RingFadeIn = 0.12f;
        private const float RingFadeOut = 0.8f;
        private const float RingJitter = 0.6f;
        private const float RootReach = 34f;
        private const float OwnershipReach = 22f;
        private const float Diagonal = 0.7071f;
        private const float Corner = 1.4142f;

        private readonly RustGrowthSettings _settings;
        private readonly int _width;
        private readonly int _height;
        private readonly int _cellCount;
        private readonly float _cellSize;
        private readonly float _minX;
        private readonly float _minZ;
        private readonly byte[] _pixels;
        private readonly byte[] _owner;
        private readonly byte[] _flags;
        private readonly float[] _value;
        private readonly float[] _speed;
        private readonly float[] _cooldown;
        private readonly int[] _frontier;
        private readonly int[] _ramp;
        private readonly int[] _queue;
        private readonly RustGridMouth[] _mouths;
        private readonly RustGridRing[] _rings;
        private readonly Vector3[] _flakes;
        private int _frontierCount;
        private int _rampCount;
        private int _solidCells;
        private int _flakeCount;
        private int _flakeCandidates;
        private bool _hasBurn;
        private int _burnMinX;
        private int _burnMinZ;
        private int _burnMaxX;
        private int _burnMaxZ;
        private float _burnCarry;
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
            _pixels = new byte[_cellCount * 2];
            _owner = new byte[_cellCount];
            _flags = new byte[_cellCount];
            _value = new float[_cellCount];
            _speed = new float[_cellCount];
            _cooldown = new float[_cellCount];
            _frontier = new int[_cellCount];
            _ramp = new int[_cellCount];
            _queue = new int[_cellCount];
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
            BuildSpeedField();
        }

        public int Width => _width;

        public int Height => _height;

        public float CellSize => _cellSize;

        public float MinX => _minX;

        public float MinZ => _minZ;

        public byte[] Pixels => _pixels;

        public bool Dirty { get; private set; } = true;

        public float Coverage => (float)_solidCells / _cellCount;

        public int FlakeCount => _flakeCount;

        public int FrontierCount => _frontierCount;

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
            return _pixels[cell * 2];
        }

        public byte BurnByte(int cell)
        {
            return _pixels[cell * 2 + 1];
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
            float a = _pixels[(za * _width + xa) * 2];
            float b = _pixels[(za * _width + xb) * 2];
            float c = _pixels[(zb * _width + xa) * 2];
            float d = _pixels[(zb * _width + xb) * 2];
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz) / 255f;
        }

        public void StampPatches(int count, int seed, Vector2 avoidCenter, float avoidRadius)
        {
            if (count <= 0)
            {
                return;
            }
            var random = new SeededRandom(seed * 7 + 3);
            var placed = new Vector2[count];
            int placedCount = 0;
            float maxX = _minX + _width * _cellSize;
            float maxZ = _minZ + _height * _cellSize;
            for (int attempt = 0; attempt < count * 40 && placedCount < count; attempt++)
            {
                var point = new Vector2(random.Range(_minX + 5f, maxX - 5f), random.Range(_minZ + 5f, maxZ - 5f));
                if ((point - avoidCenter).sqrMagnitude < avoidRadius * avoidRadius)
                {
                    continue;
                }
                bool crowded = false;
                for (int i = 0; i < placedCount; i++)
                {
                    if ((placed[i] - point).sqrMagnitude < 121f)
                    {
                        crowded = true;
                        break;
                    }
                }
                if (crowded)
                {
                    continue;
                }
                placed[placedCount++] = point;
                StampPatch(point.x, point.y, random.Range(2.2f, 5f), random.Range(0f, 300f));
            }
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
                    if (dx * dx + dz * dz < 1f)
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
            x = Mathf.Clamp(x, _minX, _minX + _width * _cellSize - 0.01f);
            z = Mathf.Clamp(z, _minZ, _minZ + _height * _cellSize - 0.01f);
            var mouth = _mouths[slot];
            mouth.Active = true;
            mouth.X = x;
            mouth.Z = z;
            mouth.CenterCell = CellIndex(x, z);
            mouth.BurstRadius = Mathf.Clamp(radius, 0f, 12f);
            mouth.BurstSpeed = Mathf.Max(_settings.InitialSpeed, mouth.BurstRadius / Mathf.Max(0.2f, _settings.BurstSeconds));
            CarveRootToNearest(slot);
            ClaimConnectedRust(slot);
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
            byte owner = (byte)(best + 1);
            for (int i = 0; i < _cellCount; i++)
            {
                if (_owner[i] == owner)
                {
                    _owner[i] = 0;
                }
            }
            return true;
        }

        public void Cleanse(float x, float z, float radius, float seconds)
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
            ring.Radius = Mathf.Clamp(radius, 0.5f, 90f);
            ring.Seconds = Mathf.Max(0.15f, seconds);
            ring.Elapsed = 0f;
            ring.Width = Mathf.Clamp(ring.Radius * 0.085f, 0.7f, 2.2f);
            ring.ClearedRadius = -1f;
            ExtendBurnRect(x, z, ring.Radius + RingJitter + _cellSize);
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

        public float RingVisual(int index, out Vector4 ring)
        {
            var source = _rings[index];
            if (!source.Active)
            {
                ring = new Vector4(0f, 0f, 0f, 1f);
                return 0f;
            }
            float t = Mathf.Clamp01(source.Elapsed / source.Seconds);
            float eased = 1f - (1f - t) * (1f - t);
            ring = new Vector4(source.X, source.Z, source.Radius * eased, source.Width);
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
            SeedMouths();
            ProcessFrontier(deltaTime);
            ProcessRamp(deltaTime);
            ProcessBurn(deltaTime);
        }

        private void BuildSpeedField()
        {
            var random = new SeededRandom(_settings.Seed);
            float o1 = random.Range(0f, 900f);
            float o2 = random.Range(0f, 900f);
            float o3 = random.Range(0f, 900f);
            float o4 = random.Range(0f, 900f);
            float o5 = random.Range(0f, 900f);
            float o6 = random.Range(0f, 900f);
            for (int z = 0; z < _height; z++)
            {
                float wz = _minZ + (z + 0.5f) * _cellSize;
                for (int x = 0; x < _width; x++)
                {
                    float wx = _minX + (x + 0.5f) * _cellSize;
                    float patch = Mathf.Clamp01((Mathf.PerlinNoise(wx * 0.07f + o1, wz * 0.07f + o2) - 0.5f) * 2.2f + 0.5f);
                    float warpX = (Mathf.PerlinNoise(wx * 0.045f + o3, wz * 0.045f + o4) - 0.5f) * 9f;
                    float warpZ = (Mathf.PerlinNoise(wx * 0.045f + o4, wz * 0.045f + o3) - 0.5f) * 9f;
                    float lineA = Mathf.Abs(Mathf.PerlinNoise((wx + warpX) * 0.085f + o5, (wz + warpZ) * 0.085f + o6) - 0.5f);
                    float lineB = Mathf.Abs(Mathf.PerlinNoise((wx - warpZ) * 0.16f + o6, (wz + warpX) * 0.16f + o5) - 0.5f);
                    float vein = Mathf.Max(1f - Smooth(0.022f, 0.055f, lineA), (1f - Smooth(0.028f, 0.065f, lineB)) * 0.6f);
                    float jitter = Hash01(x, z, _settings.Seed) * 0.3f - 0.15f;
                    _speed[z * _width + x] = (0.55f + 0.9f * patch) * (1f + _settings.VeinBoost * vein) * (1f + jitter);
                }
            }
        }

        private void StampPatch(float px, float pz, float radius, float noiseOffset)
        {
            float reach = radius * 1.4f;
            int x0 = Mathf.Clamp((int)((px - reach - _minX) / _cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp((int)((px + reach - _minX) / _cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp((int)((pz - reach - _minZ) / _cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp((int)((pz + reach - _minZ) / _cellSize), 0, _height - 1);
            for (int z = z0; z <= z1; z++)
            {
                float wz = _minZ + (z + 0.5f) * _cellSize;
                for (int x = x0; x <= x1; x++)
                {
                    float wx = _minX + (x + 0.5f) * _cellSize;
                    float dx = wx - px;
                    float dz = wz - pz;
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);
                    float edge = radius * (0.62f + 0.76f * Mathf.PerlinNoise(wx * 0.38f + noiseOffset, wz * 0.38f + noiseOffset * 0.7f));
                    if (distance >= edge)
                    {
                        continue;
                    }
                    float t = distance / edge;
                    int cell = z * _width + x;
                    int value = (int)Mathf.Lerp(255f, 150f, t * t);
                    if (value > _pixels[cell * 2])
                    {
                        SetRust(cell, (byte)value);
                    }
                }
            }
        }

        private void CarveRootToNearest(int slot)
        {
            var mouth = _mouths[slot];
            int nearest = -1;
            float best = RootReach * RootReach;
            for (int i = 0; i < MaxMouths; i++)
            {
                var other = _mouths[i];
                if (i == slot || !other.Active)
                {
                    continue;
                }
                float ox = other.X - mouth.X;
                float oz = other.Z - mouth.Z;
                float distance = ox * ox + oz * oz;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            if (nearest < 0)
            {
                return;
            }
            var target = _mouths[nearest];
            float dx = target.X - mouth.X;
            float dz = target.Z - mouth.Z;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < 1f)
            {
                return;
            }
            float sideX = -dz / length;
            float sideZ = dx / length;
            float amplitude = Mathf.Min(2.4f, length * 0.12f);
            float phase = Hash01(slot, nearest, _settings.Seed) * 6.2831f;
            int steps = Mathf.CeilToInt(length / (_cellSize * 0.5f));
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps;
                float envelope = Mathf.Sin(t * Mathf.PI);
                float wiggle = (Mathf.Sin(t * Mathf.PI * 3f + phase) + 0.35f * Mathf.Sin(t * Mathf.PI * 7f + phase * 1.7f)) * amplitude * envelope;
                float wx = mouth.X + dx * t + sideX * wiggle;
                float wz = mouth.Z + dz * t + sideZ * wiggle;
                BoostSpeed(wx, wz);
                BoostSpeed(wx + sideX * _cellSize, wz + sideZ * _cellSize);
            }
        }

        private void BoostSpeed(float x, float z)
        {
            if (!Inside(x, z))
            {
                return;
            }
            int cell = CellIndex(x, z);
            if (_speed[cell] < _settings.RootSpeed)
            {
                _speed[cell] = _settings.RootSpeed;
            }
        }

        private void ClaimConnectedRust(int slot)
        {
            var mouth = _mouths[slot];
            byte owner = (byte)(slot + 1);
            int start = mouth.CenterCell;
            if (!IsSource(start))
            {
                AddToFrontier(start, owner, 0f);
                return;
            }
            Claim(start, owner, mouth, false);
        }

        private void Claim(int start, byte owner, RustGridMouth mouth, bool dormantOnly)
        {
            float reach = OwnershipReach * OwnershipReach;
            int head = 0;
            int tail = 0;
            _queue[tail++] = start;
            _owner[start] = owner;
            while (head < tail)
            {
                int cell = _queue[head++];
                int cx = cell % _width;
                int cz = cell / _width;
                for (int dz = -1; dz <= 1; dz++)
                {
                    int nz = cz + dz;
                    if (nz < 0 || nz >= _height)
                    {
                        continue;
                    }
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx;
                        if ((dx == 0 && dz == 0) || nx < 0 || nx >= _width)
                        {
                            continue;
                        }
                        int neighbor = nz * _width + nx;
                        if (_owner[neighbor] == owner)
                        {
                            continue;
                        }
                        if (!IsSource(neighbor))
                        {
                            AddToFrontier(neighbor, owner, 0f);
                            continue;
                        }
                        if (dormantOnly && IsLivingOwner(neighbor))
                        {
                            continue;
                        }
                        float wx = _minX + (nx + 0.5f) * _cellSize - mouth.X;
                        float wz = _minZ + (nz + 0.5f) * _cellSize - mouth.Z;
                        if (wx * wx + wz * wz > reach)
                        {
                            continue;
                        }
                        _owner[neighbor] = owner;
                        _queue[tail++] = neighbor;
                    }
                }
            }
        }

        private void SeedMouths()
        {
            for (int i = 0; i < MaxMouths; i++)
            {
                var mouth = _mouths[i];
                if (!mouth.Active)
                {
                    continue;
                }
                int cell = mouth.CenterCell;
                if (_pixels[cell * 2] < SolidValue && (_flags[cell] & (InFrontier | InRamp)) == 0 && _time >= _cooldown[cell])
                {
                    AddToFrontier(cell, (byte)(i + 1), 0f);
                }
            }
        }

        private void ProcessFrontier(float deltaTime)
        {
            float inverseCell = 1f / _cellSize;
            for (int i = _frontierCount - 1; i >= 0; i--)
            {
                int cell = _frontier[i];
                int slot = _owner[cell] - 1;
                if (slot < 0 || !_mouths[slot].Active || _pixels[cell * 2] >= SolidValue)
                {
                    RemoveFrontierAt(i);
                    continue;
                }
                var mouth = _mouths[slot];
                int x = cell % _width;
                int z = cell / _width;
                float rate = cell == mouth.CenterCell ? 1f : NeighborRate(cell, x, z);
                if (rate <= 0f)
                {
                    RemoveFrontierAt(i);
                    continue;
                }
                if (_time < _cooldown[cell])
                {
                    continue;
                }
                float dx = _minX + (x + 0.5f) * _cellSize - mouth.X;
                float dz = _minZ + (z + 0.5f) * _cellSize - mouth.Z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                float progress = _value[cell] + deltaTime * GrowthSpeed(mouth, distance) * _speed[cell] * rate * inverseCell;
                if (progress >= 1f)
                {
                    RemoveFrontierAt(i);
                    Convert(cell, x, z, (byte)(slot + 1), Mathf.Min(progress - 1f, 0.9f));
                    continue;
                }
                _value[cell] = progress;
                int halo = (int)(progress * HaloValue);
                if (halo > _pixels[cell * 2])
                {
                    SetRust(cell, (byte)halo);
                }
            }
        }

        private void ProcessRamp(float deltaTime)
        {
            float fast = EstablishedValue / Mathf.Max(0.05f, _settings.RampSeconds);
            float slow = (255f - EstablishedValue) / Mathf.Max(0.05f, _settings.MatureSeconds);
            for (int i = _rampCount - 1; i >= 0; i--)
            {
                int cell = _ramp[i];
                if ((_flags[cell] & InRamp) == 0)
                {
                    RemoveRampAt(i);
                    continue;
                }
                float value = _value[cell];
                value += deltaTime * (value < EstablishedValue ? fast : slow);
                if (value >= 255f)
                {
                    SetRust(cell, 255);
                    _flags[cell] = (byte)(_flags[cell] & ~InRamp);
                    RemoveRampAt(i);
                    continue;
                }
                _value[cell] = value;
                SetRust(cell, (byte)value);
            }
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
                float eased = 1f - (1f - t) * (1f - t);
                float target = t >= 1f ? ring.Radius + RingJitter : ring.Radius * eased - ring.Width * 0.25f;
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
            int x0 = Mathf.Clamp((int)((ring.X - reach - _minX) / _cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp((int)((ring.X + reach - _minX) / _cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp((int)((ring.Z - reach - _minZ) / _cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp((int)((ring.Z + reach - _minZ) / _cellSize), 0, _height - 1);
            float reachSquared = reach * reach;
            for (int z = z0; z <= z1; z++)
            {
                float wz = _minZ + (z + 0.5f) * _cellSize;
                float dz = wz - ring.Z;
                for (int x = x0; x <= x1; x++)
                {
                    float wx = _minX + (x + 0.5f) * _cellSize;
                    float dx = wx - ring.X;
                    float squared = dx * dx + dz * dz;
                    if (squared > reachSquared)
                    {
                        continue;
                    }
                    float distance = Mathf.Sqrt(squared) + (Hash01(x, z, 17) - 0.5f) * RingJitter;
                    if (distance <= inner || distance > outer)
                    {
                        continue;
                    }
                    ClearCell(z * _width + x, x, z, wx, wz);
                }
            }
        }

        private void ClearCell(int cell, int x, int z, float wx, float wz)
        {
            int index = cell * 2;
            int rust = _pixels[index];
            int burn = rust >= SolidValue ? 255 : (rust > 0 ? 190 : 70);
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
            _flags[cell] = (byte)(_flags[cell] & ~InRamp);
            _value[cell] = 0f;
            _cooldown[cell] = _time + _settings.RegrowDelay * (0.7f + 0.6f * Hash01(x, z, 29));
            byte owner = NeighborOwner(cell, x, z);
            if (owner != 0)
            {
                AddToFrontier(cell, owner, 0f);
            }
        }

        private void AddFlakeCandidate(int x, int z, float wx, float wz)
        {
            if (Hash01(x, z, 911) > 0.2f)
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
            int slot = (int)(Hash01(x, z, _flakeCandidates) * _flakeCandidates);
            if (slot < MaxFlakes)
            {
                _flakes[slot] = point;
            }
        }

        private void ProcessBurn(float deltaTime)
        {
            if (!_hasBurn)
            {
                return;
            }
            _burnCarry += deltaTime * 255f / Mathf.Max(0.5f, _settings.BurnSeconds);
            int step = (int)_burnCarry;
            if (step <= 0)
            {
                return;
            }
            _burnCarry -= step;
            bool any = false;
            for (int z = _burnMinZ; z <= _burnMaxZ; z++)
            {
                int row = z * _width;
                for (int x = _burnMinX; x <= _burnMaxX; x++)
                {
                    int index = (row + x) * 2 + 1;
                    int burn = _pixels[index];
                    if (burn == 0)
                    {
                        continue;
                    }
                    burn = burn > step ? burn - step : 0;
                    _pixels[index] = (byte)burn;
                    any |= burn > 0;
                }
            }
            Dirty = true;
            if (!any && !AnyRingActive())
            {
                _hasBurn = false;
            }
        }

        private bool AnyRingActive()
        {
            for (int i = 0; i < MaxRings; i++)
            {
                if (_rings[i].Active)
                {
                    return true;
                }
            }
            return false;
        }

        private void ExtendBurnRect(float x, float z, float reach)
        {
            int x0 = Mathf.Clamp((int)((x - reach - _minX) / _cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp((int)((x + reach - _minX) / _cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp((int)((z - reach - _minZ) / _cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp((int)((z + reach - _minZ) / _cellSize), 0, _height - 1);
            if (!_hasBurn)
            {
                _burnMinX = x0;
                _burnMaxX = x1;
                _burnMinZ = z0;
                _burnMaxZ = z1;
                _hasBurn = true;
                return;
            }
            _burnMinX = Mathf.Min(_burnMinX, x0);
            _burnMaxX = Mathf.Max(_burnMaxX, x1);
            _burnMinZ = Mathf.Min(_burnMinZ, z0);
            _burnMaxZ = Mathf.Max(_burnMaxZ, z1);
        }

        private void Convert(int cell, int x, int z, byte owner, float carry)
        {
            _owner[cell] = owner;
            _value[cell] = Mathf.Max(_pixels[cell * 2], 1f);
            if (_rampCount < _ramp.Length)
            {
                _flags[cell] = (byte)(_flags[cell] | InRamp);
                _ramp[_rampCount++] = cell;
            }
            else
            {
                SetRust(cell, EstablishedValue);
            }
            var mouth = _mouths[owner - 1];
            for (int dz = -1; dz <= 1; dz++)
            {
                int nz = z + dz;
                if (nz < 0 || nz >= _height)
                {
                    continue;
                }
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    if ((dx == 0 && dz == 0) || nx < 0 || nx >= _width)
                    {
                        continue;
                    }
                    int neighbor = nz * _width + nx;
                    if (_pixels[neighbor * 2] >= SolidValue)
                    {
                        if (!IsLivingOwner(neighbor))
                        {
                            Claim(neighbor, owner, mouth, true);
                        }
                        continue;
                    }
                    AddToFrontier(neighbor, owner, carry);
                }
            }
        }

        private void AddToFrontier(int cell, byte owner, float progress)
        {
            byte flags = _flags[cell];
            if ((flags & InRamp) != 0 || _pixels[cell * 2] >= SolidValue)
            {
                return;
            }
            if ((flags & InFrontier) != 0)
            {
                if (!IsLivingOwner(cell))
                {
                    _owner[cell] = owner;
                }
                return;
            }
            _flags[cell] = (byte)(flags | InFrontier);
            _owner[cell] = owner;
            _value[cell] = progress;
            _frontier[_frontierCount++] = cell;
        }

        private void RemoveFrontierAt(int index)
        {
            int cell = _frontier[index];
            _flags[cell] = (byte)(_flags[cell] & ~InFrontier);
            _frontierCount--;
            _frontier[index] = _frontier[_frontierCount];
        }

        private void RemoveRampAt(int index)
        {
            _rampCount--;
            _ramp[index] = _ramp[_rampCount];
        }

        private float GrowthSpeed(RustGridMouth mouth, float distance)
        {
            float speed = 1f / (1f / _settings.InitialSpeed + 2f * _settings.Slowdown * distance);
            return distance < mouth.BurstRadius ? Mathf.Max(speed, mouth.BurstSpeed) : speed;
        }

        private float NeighborRate(int cell, int x, int z)
        {
            bool left = x > 0;
            bool right = x < _width - 1;
            bool down = z > 0;
            bool up = z < _height - 1;
            int sides = 0;
            if (left && IsSource(cell - 1))
            {
                sides++;
            }
            if (right && IsSource(cell + 1))
            {
                sides++;
            }
            if (down && IsSource(cell - _width))
            {
                sides++;
            }
            if (up && IsSource(cell + _width))
            {
                sides++;
            }
            if (sides > 0)
            {
                return sides > 1 ? Corner : 1f;
            }
            if ((left && down && IsSource(cell - _width - 1)) || (right && down && IsSource(cell - _width + 1)) || (left && up && IsSource(cell + _width - 1)) || (right && up && IsSource(cell + _width + 1)))
            {
                return Diagonal;
            }
            return 0f;
        }

        private byte NeighborOwner(int cell, int x, int z)
        {
            if (x > 0 && IsLivingSource(cell - 1))
            {
                return _owner[cell - 1];
            }
            if (x < _width - 1 && IsLivingSource(cell + 1))
            {
                return _owner[cell + 1];
            }
            if (z > 0 && IsLivingSource(cell - _width))
            {
                return _owner[cell - _width];
            }
            if (z < _height - 1 && IsLivingSource(cell + _width))
            {
                return _owner[cell + _width];
            }
            return 0;
        }

        private bool IsLivingSource(int cell)
        {
            return IsLivingOwner(cell) && IsSource(cell);
        }

        private bool IsLivingOwner(int cell)
        {
            int slot = _owner[cell] - 1;
            return slot >= 0 && _mouths[slot].Active;
        }

        private bool IsSource(int cell)
        {
            return _pixels[cell * 2] >= SolidValue || (_flags[cell] & InRamp) != 0;
        }

        private void SetRust(int cell, byte value)
        {
            int index = cell * 2;
            byte old = _pixels[index];
            if (old == value)
            {
                return;
            }
            if (old < SolidValue && value >= SolidValue)
            {
                _solidCells++;
            }
            else if (old >= SolidValue && value < SolidValue)
            {
                _solidCells--;
            }
            _pixels[index] = value;
            Dirty = true;
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Hash01(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }
    }
}
