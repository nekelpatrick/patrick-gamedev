using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal sealed class RustThorns
    {
        private const int MaxPerGroup = 500;
        private const int Variants = 3;
        private const float ChunkSize = 32f;
        private const float GrowSeconds = 2.6f;
        private const float BurnSeconds = 0.3f;
        private const byte GrowLimit = 205;
        private const byte KeepLimit = 120;
        private const float Hidden = 0.0005f;
        private const float CampMargin = 2f;

        private readonly Mesh[] _meshes;
        private readonly Matrix4x4[] _matrices;
        private readonly Vector3[] _positions;
        private readonly Quaternion[] _rotations;
        private readonly float[] _size;
        private readonly float[] _grow;
        private readonly bool[] _alive;
        private readonly bool[] _blocked;
        private readonly bool[] _stale;
        private readonly int[] _cells;
        private readonly int[] _groupStart;
        private readonly int[] _groupCount;
        private readonly int[] _groupMesh;
        private readonly RenderParams[] _params;
        private readonly int _count;
        private readonly int _groups;

        public RustThorns(RustGrid grid, Bounds area, Material material, Mesh[] meshes, float spacing, float minSize, float maxSize, int seed, float nearReach, float farDensity)
        {
            _meshes = meshes;
            spacing = Mathf.Max(0.6f, spacing);
            var random = new SeededRandom(seed);
            float clumpX = random.Range(0f, 500f);
            float clumpZ = random.Range(0f, 500f);
            int columns = Mathf.Max(1, Mathf.FloorToInt((area.size.x - 1f) / spacing));
            int rows = Mathf.Max(1, Mathf.FloorToInt((area.size.z - 1f) / spacing));
            int chunksX = Mathf.Max(1, Mathf.CeilToInt(area.size.x / ChunkSize));
            int chunksZ = Mathf.Max(1, Mathf.CeilToInt(area.size.z / ChunkSize));
            int groupSlots = chunksX * chunksZ * Variants;
            int capacity = columns * rows;
            var candidatePosition = new Vector3[capacity];
            var candidateSize = new float[capacity];
            var candidateGroup = new int[capacity];
            var slotCounts = new int[groupSlots];
            int accepted = 0;
            float campReach = WorldLayout.CampRadius + CampMargin;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float x = area.min.x + 0.5f + (column + random.Range(0.1f, 0.9f)) * spacing;
                    float z = area.min.z + 0.5f + (row + random.Range(0.1f, 0.9f)) * spacing;
                    float clump = Mathf.PerlinNoise(x * 0.085f + clumpX, z * 0.085f + clumpZ);
                    float near = Nearness(x, z, nearReach, out bool insideMouth);
                    float campX = x - WorldLayout.Camp.x;
                    float campZ = z - WorldLayout.Camp.z;
                    float chance = Mathf.Clamp01((clump - 0.46f) * 3.2f + near * 0.35f) * Mathf.Lerp(farDensity, 1f, near);
                    if (insideMouth || campX * campX + campZ * campZ < campReach * campReach || random.Value() > chance)
                    {
                        continue;
                    }
                    int chunkX = Mathf.Clamp((int)((x - area.min.x) / ChunkSize), 0, chunksX - 1);
                    int chunkZ = Mathf.Clamp((int)((z - area.min.z) / ChunkSize), 0, chunksZ - 1);
                    int variant = Mathf.Min(Variants - 1, (int)(random.Value() * Variants));
                    int slot = (chunkZ * chunksX + chunkX) * Variants + variant;
                    if (slotCounts[slot] >= MaxPerGroup)
                    {
                        continue;
                    }
                    candidatePosition[accepted] = new Vector3(x, 0f, z);
                    candidateSize[accepted] = Mathf.Lerp(minSize, maxSize, random.Value() * 0.6f + clump * 0.4f) * (0.8f + 0.5f * near);
                    candidateGroup[accepted] = slot;
                    slotCounts[slot]++;
                    accepted++;
                }
            }

            _count = accepted;
            _matrices = new Matrix4x4[_count];
            _positions = new Vector3[_count];
            _rotations = new Quaternion[_count];
            _size = new float[_count];
            _grow = new float[_count];
            _alive = new bool[_count];
            _blocked = new bool[_count];
            _stale = new bool[_count];
            _cells = new int[_count];

            int used = 0;
            for (int slot = 0; slot < groupSlots; slot++)
            {
                if (slotCounts[slot] > 0)
                {
                    used++;
                }
            }
            _groups = used;
            _groupStart = new int[used];
            _groupCount = new int[used];
            _groupMesh = new int[used];
            _params = new RenderParams[used];
            var slotOffset = new int[groupSlots];
            int group = 0;
            int offset = 0;
            for (int slot = 0; slot < groupSlots; slot++)
            {
                slotOffset[slot] = offset;
                if (slotCounts[slot] == 0)
                {
                    continue;
                }
                _groupStart[group] = offset;
                _groupCount[group] = slotCounts[slot];
                _groupMesh[group] = slot % Variants;
                offset += slotCounts[slot];
                group++;
            }

            var fill = new int[groupSlots];
            for (int i = 0; i < accepted; i++)
            {
                int slot = candidateGroup[i];
                int index = slotOffset[slot] + fill[slot]++;
                Vector3 position = candidatePosition[i];
                _positions[index] = position;
                _size[index] = candidateSize[i];
                _rotations[index] = Quaternion.Euler(random.Range(-6f, 6f), random.Range(0f, 360f), random.Range(-6f, 6f));
                _cells[index] = grid.Inside(position.x, position.z) ? grid.CellIndex(position.x, position.z) : -1;
            }

            float deformShare = BlightLife.DeformShare(MaterialFloat(material, "_Sway"), MaterialFloat(material, "_ReachMax"), MaterialFloat(material, "_RecoilPush"));
            for (int g = 0; g < _groups; g++)
            {
                int start = _groupStart[g];
                int end = start + _groupCount[g];
                Vector3 min = _positions[start];
                Vector3 max = _positions[start];
                float groupSize = _size[start];
                for (int i = start + 1; i < end; i++)
                {
                    min = Vector3.Min(min, _positions[i]);
                    max = Vector3.Max(max, _positions[i]);
                    groupSize = Mathf.Max(groupSize, _size[i]);
                }
                var mesh = meshes[_groupMesh[g]];
                var meshBounds = mesh != null ? mesh.bounds : new Bounds(Vector3.zero, Vector3.one);
                float extentX = Mathf.Max(-meshBounds.min.x, meshBounds.max.x);
                float extentZ = Mathf.Max(-meshBounds.min.z, meshBounds.max.z);
                float restReach = Mathf.Sqrt(extentX * extentX + extentZ * extentZ) * groupSize;
                float side = BlightLife.TendrilReach(restReach, deformShare);
                float top = Mathf.Max(0f, meshBounds.max.y) * groupSize + restReach * 0.15f + BlightLife.HeaveCap;
                float bottom = Mathf.Max(0f, -meshBounds.min.y) * groupSize + restReach * 0.3f + BlightLife.HeaveCap;
                var bounds = new Bounds();
                bounds.SetMinMax(min - new Vector3(side, bottom, side), max + new Vector3(side, top, side));
                var renderParams = new RenderParams(material);
                renderParams.worldBounds = bounds;
                renderParams.shadowCastingMode = ShadowCastingMode.On;
                renderParams.receiveShadows = true;
                renderParams.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderParams.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                _params[g] = renderParams;
            }

            UpdateTargets(grid);
            for (int i = 0; i < _count; i++)
            {
                _grow[i] = _alive[i] ? 1f : 0f;
                _stale[i] = true;
            }
        }

        public int Count => _count;

        private static float MaterialFloat(Material material, string property)
        {
            return material != null && material.HasProperty(property) ? material.GetFloat(property) : 0f;
        }

        private static float Nearness(float x, float z, float reach, out bool insideMouth)
        {
            float near = 0f;
            insideMouth = false;
            for (int i = 0; i < WorldLayout.RegionCount; i++)
            {
                Vector3 mouth = WorldLayout.MouthPosition(i);
                float dx = x - mouth.x;
                float dz = z - mouth.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz) - WorldLayout.MouthRadius(i);
                if (distance < 0.6f)
                {
                    insideMouth = true;
                }
                float closeness = 1f - Mathf.Clamp01(distance / Mathf.Max(1f, reach));
                if (closeness > near)
                {
                    near = closeness;
                }
            }
            return near * near;
        }

        public void UpdateTargets(RustGrid grid)
        {
            for (int i = 0; i < _count; i++)
            {
                int cell = _cells[i];
                if (_blocked[i] || cell < 0)
                {
                    _alive[i] = false;
                    continue;
                }
                byte rust = grid.RustByte(cell);
                _alive[i] = rust >= GrowLimit || (_alive[i] && rust >= KeepLimit);
            }
        }

        public void Block(Vector3 center, float radius)
        {
            float squared = radius * radius;
            for (int i = 0; i < _count; i++)
            {
                float dx = _positions[i].x - center.x;
                float dz = _positions[i].z - center.z;
                if (dx * dx + dz * dz <= squared)
                {
                    _blocked[i] = true;
                    _alive[i] = false;
                    _grow[i] = 0f;
                    _stale[i] = true;
                }
            }
        }

        public void Render(float deltaTime)
        {
            float grow = deltaTime / GrowSeconds;
            float burn = deltaTime / BurnSeconds;
            var hidden = new Vector3(Hidden, Hidden, Hidden);
            for (int g = 0; g < _groups; g++)
            {
                int start = _groupStart[g];
                int end = start + _groupCount[g];
                bool visible = false;
                for (int i = start; i < end; i++)
                {
                    float previous = _grow[i];
                    float value = previous;
                    if (_alive[i])
                    {
                        value = value + grow < 1f ? value + grow : 1f;
                    }
                    else
                    {
                        value = value - burn > 0f ? value - burn : 0f;
                    }
                    _grow[i] = value;
                    bool shown = value >= 0.02f;
                    visible |= shown;
                    if (value == previous && !_stale[i])
                    {
                        continue;
                    }
                    _stale[i] = false;
                    Vector3 position = _positions[i];
                    if (!shown)
                    {
                        _matrices[i] = Matrix4x4.TRS(position, Quaternion.identity, hidden);
                        continue;
                    }
                    float eased = value * value * (3f - 2f * value);
                    float size = _size[i];
                    position.y = (eased - 1f) * size * 0.45f;
                    float scale = size * (0.35f + 0.65f * eased);
                    _matrices[i] = Matrix4x4.TRS(position, _rotations[i], new Vector3(scale, scale, scale));
                }
                if (visible)
                {
                    Graphics.RenderMeshInstanced(in _params[g], _meshes[_groupMesh[g]], 0, _matrices, _groupCount[g], _groupStart[g]);
                }
            }
        }
    }
}
