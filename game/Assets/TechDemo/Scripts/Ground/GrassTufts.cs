using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal sealed class GrassTufts
    {
        private const int MaxPerGroup = 500;
        private const float ChunkSize = 24f;
        private const float WitherSeconds = 0.6f;
        private const float RegrowSeconds = 3.5f;
        private const byte RustLimit = 50;
        private const byte BurnLimit = 90;
        private const byte LifeLimit = 150;
        private const float Hidden = 0.0005f;

        private readonly Mesh[] _meshes;
        private readonly Matrix4x4[] _matrices;
        private readonly Vector3[] _positions;
        private readonly float[] _width;
        private readonly float[] _height;
        private readonly float[] _phase;
        private readonly float[] _mirror;
        private readonly float[] _grow;
        private readonly bool[] _alive;
        private readonly bool[] _blocked;
        private readonly bool[] _shown;
        private readonly int[] _cells;
        private readonly int[] _groupStart;
        private readonly int[] _groupCount;
        private readonly int[] _groupMesh;
        private readonly RenderParams[] _params;
        private readonly int _count;
        private readonly int _groups;

        public GrassTufts(RustGrid grid, Bounds area, Material material, Mesh meshA, Mesh meshB, float spacing, float minHeight, float maxHeight, int seed)
        {
            _meshes = new[] { meshA, meshB };
            spacing = Mathf.Max(0.4f, spacing);
            var random = new SeededRandom(seed);
            float clumpX = random.Range(0f, 500f);
            float clumpZ = random.Range(0f, 500f);
            float minX = area.min.x + 0.3f;
            float minZ = area.min.z + 0.3f;
            int columns = Mathf.Max(1, Mathf.FloorToInt((area.size.x - 0.6f) / spacing));
            int rows = Mathf.Max(1, Mathf.FloorToInt((area.size.z - 0.6f) / spacing));
            int chunksX = Mathf.Max(1, Mathf.CeilToInt(area.size.x / ChunkSize));
            int chunksZ = Mathf.Max(1, Mathf.CeilToInt(area.size.z / ChunkSize));
            int groupSlots = chunksX * chunksZ * 2;
            int capacity = columns * rows;
            var candidatePosition = new Vector3[capacity];
            var candidateScale = new Vector2[capacity];
            var candidateGroup = new int[capacity];
            var slotCounts = new int[groupSlots];
            int accepted = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float x = minX + (column + random.Range(0.1f, 0.9f)) * spacing;
                    float z = minZ + (row + random.Range(0.1f, 0.9f)) * spacing;
                    float clump = Mathf.PerlinNoise(x * 0.11f + clumpX, z * 0.11f + clumpZ);
                    float detail = Mathf.PerlinNoise(x * 0.37f + clumpZ, z * 0.37f + clumpX);
                    float density = clump * 0.75f + detail * 0.35f;
                    if (random.Value() > Mathf.Clamp01((density - 0.38f) * 2.4f))
                    {
                        continue;
                    }
                    int chunkX = Mathf.Clamp((int)((x - area.min.x) / ChunkSize), 0, chunksX - 1);
                    int chunkZ = Mathf.Clamp((int)((z - area.min.z) / ChunkSize), 0, chunksZ - 1);
                    int variant = random.Value() < 0.55f ? 0 : 1;
                    int slot = (chunkZ * chunksX + chunkX) * 2 + variant;
                    if (slotCounts[slot] >= MaxPerGroup)
                    {
                        continue;
                    }
                    float size = Mathf.Lerp(0.75f, 1.2f, clump) * random.Range(0.8f, 1.15f);
                    candidatePosition[accepted] = new Vector3(x, -0.02f, z);
                    candidateScale[accepted] = new Vector2(random.Range(0.55f, 0.95f) * size, Mathf.Lerp(minHeight, maxHeight, random.Value()) * size);
                    candidateGroup[accepted] = slot;
                    slotCounts[slot]++;
                    accepted++;
                }
            }

            _count = accepted;
            _matrices = new Matrix4x4[_count];
            _positions = new Vector3[_count];
            _width = new float[_count];
            _height = new float[_count];
            _phase = new float[_count];
            _mirror = new float[_count];
            _grow = new float[_count];
            _alive = new bool[_count];
            _blocked = new bool[_count];
            _shown = new bool[_count];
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
                _groupMesh[group] = slot % 2;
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
                _width[index] = candidateScale[i].x;
                _height[index] = candidateScale[i].y;
                _phase[index] = random.Range(0f, 6.2831f);
                _mirror[index] = random.Value() < 0.5f ? -1f : 1f;
                _cells[index] = grid.Inside(position.x, position.z) ? grid.CellIndex(position.x, position.z) : -1;
                _matrices[index] = HiddenMatrix(position);
            }

            for (int g = 0; g < _groups; g++)
            {
                int start = _groupStart[g];
                int end = start + _groupCount[g];
                Vector3 min = _positions[start];
                Vector3 max = _positions[start];
                for (int i = start + 1; i < end; i++)
                {
                    min = Vector3.Min(min, _positions[i]);
                    max = Vector3.Max(max, _positions[i]);
                }
                var bounds = new Bounds();
                bounds.SetMinMax(min - new Vector3(1.2f, 0.1f, 1.2f), max + new Vector3(1.2f, maxHeight * 1.5f, 1.2f));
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
            }
        }

        public int Count => _count;

        public int GroupCount => _groups;

        public void UpdateTargets(RustGrid grid)
        {
            for (int i = 0; i < _count; i++)
            {
                int cell = _cells[i];
                _alive[i] = !_blocked[i] && cell >= 0 && grid.LifeByte(cell) >= LifeLimit && grid.RustByte(cell) < RustLimit && grid.BurnByte(cell) < BurnLimit;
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
                }
            }
        }

        public void Render(float time, float deltaTime)
        {
            float wither = deltaTime / WitherSeconds;
            float regrow = deltaTime / RegrowSeconds;
            float gustA = time * 1.3f;
            float gustB = time * 2.9f;
            for (int g = 0; g < _groups; g++)
            {
                int start = _groupStart[g];
                int end = start + _groupCount[g];
                bool visible = false;
                for (int i = start; i < end; i++)
                {
                    float grow = _grow[i];
                    if (_alive[i])
                    {
                        grow = grow + regrow < 1f ? grow + regrow : 1f;
                    }
                    else
                    {
                        grow = grow - wither > 0f ? grow - wither : 0f;
                    }
                    _grow[i] = grow;
                    Vector3 position = _positions[i];
                    if (grow < 0.02f)
                    {
                        if (_shown[i])
                        {
                            _shown[i] = false;
                            _matrices[i] = HiddenMatrix(position);
                        }
                        continue;
                    }
                    _shown[i] = true;
                    visible = true;
                    var matrix = new Matrix4x4();
                    matrix.m33 = 1f;
                    matrix.m22 = 1f;
                    matrix.m03 = position.x;
                    matrix.m13 = position.y;
                    matrix.m23 = position.z;
                    float eased = grow * grow * (3f - 2f * grow);
                    float height = _height[i] * eased;
                    float wind = Mathf.Sin(gustA + position.x * 0.11f + position.z * 0.07f) * 0.6f + Mathf.Sin(gustB + _phase[i]) * 0.4f;
                    matrix.m00 = _mirror[i] * _width[i] * (0.55f + 0.45f * eased);
                    matrix.m11 = height;
                    matrix.m01 = (0.05f + wind * 0.11f) * height;
                    matrix.m21 = 0.08f * height;
                    _matrices[i] = matrix;
                }
                if (visible)
                {
                    Graphics.RenderMeshInstanced(in _params[g], _meshes[_groupMesh[g]], 0, _matrices, _groupCount[g], _groupStart[g]);
                }
            }
        }

        private static Matrix4x4 HiddenMatrix(Vector3 position)
        {
            var matrix = new Matrix4x4();
            matrix.m00 = Hidden;
            matrix.m11 = Hidden;
            matrix.m22 = 1f;
            matrix.m33 = 1f;
            matrix.m03 = position.x;
            matrix.m13 = position.y;
            matrix.m23 = position.z;
            return matrix;
        }
    }
}
