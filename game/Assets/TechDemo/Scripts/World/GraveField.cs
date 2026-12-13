using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class GraveField
    {
        private const int EarthSubmesh = 0;
        private const int WoodSubmesh = 1;
        private const int StoneSubmesh = 2;
        private const int Rings = 4;
        private const int Segments = 16;
        private const float Tau = Mathf.PI * 2f;
        private const float ClodHeight = 0.045f;
        private const float ObstacleRadius = 0.5f;
        private const float BlockMargin = 0.3f;
        private const float MouthKeep = 1.8f;
        private const float BeaconKeep = 2.4f;
        private const float CampKeep = 1.5f;
        private const float WallKeep = 1.6f;
        private const float EdgeX = 29f;
        private const float StoneShare = 0.3f;
        private const float DustScale = 0.55f;
        private const float GrassClear = 1.1f;
        private const float RowShift = 2.3f;

        private readonly ArenaKit _kit;
        private readonly int _region;
        private readonly List<Vector3> _centers = new List<Vector3>(64);
        private readonly List<float> _yaws = new List<float>(64);
        private readonly List<int> _heapOf = new List<int>(64);
        private readonly List<int> _slots = new List<int>(64);
        private readonly List<bool> _stones = new List<bool>(64);
        private readonly List<int> _heapItems = new List<int>(32);
        private readonly List<Vector3> _heapCenters = new List<Vector3>(32);
        private Vector3[] _pivots = new Vector3[0];
        private Vector3[] _rights = new Vector3[0];
        private int[] _moundFirst = new int[0];
        private int[] _moundCount = new int[0];
        private int[] _markerFirst = new int[0];
        private int[] _markerCount = new int[0];
        private float[] _start = new float[0];
        private bool[] _settled = new bool[0];
        private bool[] _dusted = new bool[0];
        private float[] _heapStart = new float[0];
        private bool[] _heapDone = new bool[0];
        private float[] _obstacleRadii = new float[0];
        private int[] _obstacleOf = new int[0];
        private Vector3[] _rest;
        private Vector3[] _restNormals;
        private Vector3[] _work;
        private Vector3[] _workNormals;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private VfxLibrary _vfx;
        private int _obstacleFrom;
        private int _obstacleTo;
        private float _clock;
        private bool _active;

        private GraveField(ArenaKit kit, int region)
        {
            _kit = kit;
            _region = region;
        }

        public int Region => _region;

        public int Count => _centers.Count;

        public int HeapCount => _heapItems.Count;

        public int Raised { get; private set; }

        public bool Begun { get; private set; }

        public bool Active => _active;

        public bool Visible => _renderer != null && _renderer.enabled;

        public static GraveField Build(ArenaKit kit, int region)
        {
            var field = new GraveField(kit, region);
            field.Lay();
            field.Mould();
            return field;
        }

        public Vector3 Center(int grave)
        {
            return _centers[grave];
        }

        public float HeapBuried(int heap)
        {
            return _kit.Decals.Buried(_heapItems[heap]);
        }

        public void Begin(float reach, float waveSeconds, bool instant)
        {
            if (Begun)
            {
                return;
            }
            Begun = true;
            _clock = 0f;
            _vfx = _kit.Context != null ? _kit.Context.Vfx : null;
            var mouth = WorldLayout.MouthPosition(_region);
            for (var g = 0; g < _centers.Count; g++)
            {
                var arrival = instant ? 0f : GraveMath.Arrival(reach, waveSeconds, Flat(_centers[g] - mouth));
                _start[g] = GraveMath.GraveStart(arrival, _slots[g]);
            }
            for (var h = 0; h < _heapItems.Count; h++)
            {
                var arrival = instant ? 0f : GraveMath.Arrival(reach, waveSeconds, Flat(_heapCenters[h] - mouth));
                _heapStart[h] = GraveMath.BodyStart(arrival);
            }
            if (instant)
            {
                Finish();
                return;
            }
            for (var g = 0; g < _centers.Count; g++)
            {
                Pose(g, 0f);
            }
            Upload();
            if (_renderer != null)
            {
                _renderer.enabled = true;
            }
            _active = true;
        }

        public void Tick(float deltaTime)
        {
            if (!_active)
            {
                return;
            }
            _clock += deltaTime;
            var pending = false;
            var changed = false;
            var raised = 0;
            var end = GraveMath.GraveEnd(0f);
            for (var g = 0; g < _centers.Count; g++)
            {
                var since = _clock - _start[g];
                if (since >= GraveMath.MoundSeconds)
                {
                    raised++;
                }
                if (_settled[g])
                {
                    continue;
                }
                if (since < 0f)
                {
                    pending = true;
                    continue;
                }
                if (!_dusted[g])
                {
                    _dusted[g] = true;
                    Dust(_centers[g], Quaternion.Euler(0f, _yaws[g], 0f) * Vector3.forward);
                    if (g < _obstacleOf.Length)
                    {
                        _kit.Obstacles.EnableOne(_obstacleOf[g], ObstacleRadius);
                    }
                }
                if (since >= end)
                {
                    Pose(g, end);
                    _settled[g] = true;
                }
                else
                {
                    Pose(g, since);
                    pending = true;
                }
                changed = true;
            }
            var decals = _kit.Decals;
            for (var h = 0; h < _heapItems.Count; h++)
            {
                if (_heapDone[h])
                {
                    continue;
                }
                var since = _clock - _heapStart[h];
                if (since < 0f)
                {
                    pending = true;
                    continue;
                }
                var body = GraveMath.Body(since);
                decals.Bury(_heapItems[h], body);
                if (body >= 1f)
                {
                    _heapDone[h] = true;
                }
                else
                {
                    pending = true;
                }
            }
            decals.Flush();
            if (changed)
            {
                Upload();
            }
            Raised = raised;
            _active = pending;
        }

        private void Finish()
        {
            var end = GraveMath.GraveEnd(0f);
            for (var g = 0; g < _centers.Count; g++)
            {
                Pose(g, end);
                _settled[g] = true;
                _dusted[g] = true;
            }
            if (_obstacleTo > _obstacleFrom)
            {
                _kit.Obstacles.Enable(_obstacleFrom, _obstacleTo, _obstacleRadii);
            }
            var decals = _kit.Decals;
            for (var h = 0; h < _heapItems.Count; h++)
            {
                decals.Bury(_heapItems[h], 1f);
                _heapDone[h] = true;
            }
            decals.Flush();
            Upload();
            if (_renderer != null)
            {
                _renderer.enabled = true;
            }
            Raised = _centers.Count;
            _active = false;
        }

        private void Pose(int grave, float since)
        {
            if (_work == null)
            {
                return;
            }
            var rise = GraveMath.Mound(since);
            var raise = GraveMath.Marker(since);
            var center = _centers[grave];
            var end = _moundFirst[grave] + _moundCount[grave];
            for (var v = _moundFirst[grave]; v < end; v++)
            {
                _work[v] = GraveMath.MoundVertex(_rest[v], center, rise);
            }
            var tilt = GraveMath.MarkerTilt(_rights[grave], raise);
            var pivot = _pivots[grave];
            end = _markerFirst[grave] + _markerCount[grave];
            for (var v = _markerFirst[grave]; v < end; v++)
            {
                _work[v] = GraveMath.MarkerVertex(_rest[v], pivot, tilt, raise);
                _workNormals[v] = tilt * _restNormals[v];
            }
        }

        private void Upload()
        {
            if (_mesh == null)
            {
                return;
            }
            _mesh.SetVertices(_work);
            _mesh.SetNormals(_workNormals);
        }

        private void Dust(Vector3 center, Vector3 along)
        {
            if (_vfx != null)
            {
                _vfx.Play(VfxKind.GraveSettle, center, along, DustScale);
            }
        }

        private void Lay()
        {
            var decals = _kit.Decals;
            var random = new SeededRandom(_kit.Seed + 5101 + _region * 97);
            for (var i = 0; i < decals.Count; i++)
            {
                decals.Get(i, out var position, out var size, out var kind);
                if (WorldLayout.RegionAt(position) != _region)
                {
                    continue;
                }
                var heap = _heapItems.Count;
                _heapItems.Add(i);
                _heapCenters.Add(position);
                var count = GraveMath.RowCount(kind, size);
                var yaw = GraveMath.LayYaw + random.Range(-7f, 7f);
                if (Row(position, yaw, count, heap, random) > 0)
                {
                    continue;
                }
                if (Row(position + new Vector3(-RowShift, 0f, 0f), yaw, count, heap, random) > 0)
                {
                    continue;
                }
                Row(position + new Vector3(RowShift, 0f, 0f), yaw, count, heap, random);
            }
        }

        private int Row(Vector3 origin, float yaw, int count, int heap, SeededRandom random)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            var placed = 0;
            for (var k = 0; k < count; k++)
            {
                var offset = rotation * new Vector3(GraveMath.RowOffset(k, count, GraveMath.Spacing), 0f, random.Range(-0.15f, 0.15f));
                var center = origin + offset;
                center.y = 0f;
                var graveYaw = yaw + random.Range(-3f, 3f);
                var stone = random.Value() < StoneShare;
                if (!Fits(center, graveYaw))
                {
                    continue;
                }
                _centers.Add(center);
                _yaws.Add(graveYaw);
                _heapOf.Add(heap);
                _slots.Add(placed);
                _stones.Add(stone);
                placed++;
            }
            return placed;
        }

        private bool Fits(Vector3 center, float yaw)
        {
            if (Mathf.Abs(center.x) > EdgeX)
            {
                return false;
            }
            if (center.z < WorldLayout.RegionMinZ(_region) + WallKeep || center.z > WorldLayout.RegionMaxZ(_region) - WallKeep)
            {
                return false;
            }
            var mouth = WorldLayout.MouthPosition(_region);
            var mouthRadius = WorldLayout.MouthRadius(_region);
            if (Flat(center - mouth) < mouthRadius + MouthKeep)
            {
                return false;
            }
            var beacon = mouth + new Vector3(0f, 0f, -(mouthRadius * 1.12f + 0.8f));
            if (Flat(center - beacon) < BeaconKeep)
            {
                return false;
            }
            if (Flat(center - WorldLayout.Camp) < WorldLayout.CampRadius + CampKeep)
            {
                return false;
            }
            var along = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (GraveMath.HalfLength * 0.85f);
            var obstacles = _kit.Obstacles;
            if (obstacles.Blocked(center, BlockMargin) || obstacles.Blocked(center + along, BlockMargin * 0.6f) || obstacles.Blocked(center - along, BlockMargin * 0.6f))
            {
                return false;
            }
            var flat = GraveMath.Footprint(center);
            for (var g = 0; g < _centers.Count; g++)
            {
                if (GraveMath.Overlaps(flat, GraveMath.Footprint(_centers[g])))
                {
                    return false;
                }
            }
            return true;
        }

        private void Mould()
        {
            var count = _centers.Count;
            _pivots = new Vector3[count];
            _rights = new Vector3[count];
            _moundFirst = new int[count];
            _moundCount = new int[count];
            _markerFirst = new int[count];
            _markerCount = new int[count];
            _start = new float[count];
            _settled = new bool[count];
            _dusted = new bool[count];
            _heapStart = new float[_heapItems.Count];
            _heapDone = new bool[_heapItems.Count];
            if (count == 0)
            {
                return;
            }
            var mesh = _kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(0.9f);
            var random = new SeededRandom(_kit.Seed + 6203 + _region * 131);
            for (var g = 0; g < count; g++)
            {
                var center = _centers[g];
                var rotation = Quaternion.Euler(0f, _yaws[g], 0f);
                _rights[g] = rotation * Vector3.right;
                var head = center + rotation * new Vector3(0f, 0f, GraveMath.HalfLength - 0.12f);
                head.y = 0f;
                _pivots[g] = head;
                _moundFirst[g] = mesh.VertexCount;
                Mound(mesh, center, rotation, _kit.Seed + _region * 1009 + g * 37);
                _moundCount[g] = mesh.VertexCount - _moundFirst[g];
                _markerFirst[g] = mesh.VertexCount;
                var yaw = random.Range(-GraveMath.MarkerTurn, GraveMath.MarkerTurn);
                var lean = random.Range(-5f, 5f);
                if (_stones[g])
                {
                    mesh.Submesh(StoneSubmesh);
                    Stone(mesh, head, yaw, lean, random);
                }
                else
                {
                    mesh.Submesh(WoodSubmesh);
                    SetDressing.GraveCross(mesh, head, random.Range(1.05f, 1.3f), lean, yaw);
                }
                mesh.Place(Vector3.zero);
                _markerCount[g] = mesh.VertexCount - _markerFirst[g];
            }
            var materials = _kit.Materials;
            _mesh = mesh.ToMesh("Graves");
            _mesh.MarkDynamic();
            var bounds = _mesh.bounds;
            bounds.Expand(new Vector3(0.5f, 1.6f, 0.5f));
            _mesh.bounds = bounds;
            _rest = _mesh.vertices;
            _restNormals = _mesh.normals;
            _work = (Vector3[])_rest.Clone();
            _workNormals = (Vector3[])_restNormals.Clone();
            var host = _kit.Piece("Graves", _kit.DynamicRoot, Vector3.zero, Quaternion.identity, _mesh, ArenaMaterials.Set(materials.GraveEarth, materials.Wood, materials.Stone), true, false);
            _renderer = host.GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            var rust = _kit.Context != null ? _kit.Context.Rust : null;
            if (rust != null)
            {
                for (var g = 0; g < count; g++)
                {
                    rust.ClearGrass(_centers[g], GrassClear);
                }
            }
            var obstacles = _kit.Obstacles;
            _obstacleFrom = obstacles.Count;
            _obstacleOf = new int[count];
            for (var g = 0; g < count; g++)
            {
                var before = obstacles.Count;
                obstacles.Add(_centers[g], ObstacleRadius);
                _obstacleOf[g] = obstacles.Count > before ? before : -1;
            }
            _obstacleTo = obstacles.Count;
            obstacles.Disable(_obstacleFrom, _obstacleTo);
            _obstacleRadii = new float[_obstacleTo - _obstacleFrom];
            for (var i = 0; i < _obstacleRadii.Length; i++)
            {
                _obstacleRadii[i] = ObstacleRadius;
            }
        }

        private static void Mound(MeshBuilder mesh, Vector3 center, Quaternion rotation, int seed)
        {
            mesh.Submesh(EarthSubmesh);
            mesh.Place(center, rotation);
            var a = GraveMath.HalfWidth;
            var b = GraveMath.HalfLength;
            var peak = GraveMath.MoundHeight * (0.85f + 0.3f * WorldNoise.Hash(seed, 11));
            var top = mesh.Vertex(new Vector3(0f, peak, 0f), Vector3.up, Vector2.zero);
            for (var r = 1; r <= Rings; r++)
            {
                var f = (float)r / Rings;
                var shoulder = f * f * f * f;
                for (var s = 0; s < Segments; s++)
                {
                    var angle = s * Tau / Segments;
                    var c = Mathf.Cos(angle);
                    var n = Mathf.Sin(angle);
                    var wobble = r == Rings ? 1f + 0.1f * (WorldNoise.Hash(s, seed) - 0.5f) : 1f;
                    var x = Mathf.Sign(c) * Mathf.Sqrt(Mathf.Abs(c)) * a * f * wobble;
                    var z = Mathf.Sign(n) * Mathf.Sqrt(Mathf.Abs(n)) * b * f * wobble;
                    var clod = (WorldNoise.Hash(r * 31 + s, seed + 3) - 0.5f) * ClodHeight;
                    var y = r == Rings ? -0.05f : peak * (1f - shoulder) + clod;
                    var slope = 4f * peak * f * f;
                    var normal = new Vector3(slope * x / (a * a) + clod * 3f, 1f, slope * z / (b * b) - clod * 2f).normalized;
                    mesh.Vertex(new Vector3(x, y, z), normal, new Vector2(x, z));
                }
            }
            for (var s = 0; s < Segments; s++)
            {
                var next = (s + 1) % Segments;
                mesh.Indices(top, top + 1 + next, top + 1 + s);
            }
            for (var r = 1; r < Rings; r++)
            {
                var inner = top + 1 + (r - 1) * Segments;
                var outer = inner + Segments;
                for (var s = 0; s < Segments; s++)
                {
                    var next = (s + 1) % Segments;
                    mesh.Indices(inner + s, inner + next, outer + s);
                    mesh.Indices(inner + next, outer + next, outer + s);
                }
            }
            mesh.Place(Vector3.zero);
        }

        private static void Stone(MeshBuilder mesh, Vector3 foot, float yaw, float lean, SeededRandom random)
        {
            mesh.Place(foot, Quaternion.Euler(lean, yaw, lean * 0.5f));
            var w = random.Range(0.21f, 0.28f);
            var t = random.Range(0.06f, 0.08f);
            var h = random.Range(0.6f, 0.82f);
            var left = h * random.Range(0.86f, 1f);
            var right = h * random.Range(0.86f, 1f);
            var taper = random.Range(0.78f, 0.9f);
            mesh.Hexa(
                new Vector3(-w, -0.3f, -t),
                new Vector3(w, -0.3f, -t),
                new Vector3(w, -0.3f, t),
                new Vector3(-w, -0.3f, t),
                new Vector3(-w * taper, left, -t * 0.85f),
                new Vector3(w * taper, right, -t * 0.85f),
                new Vector3(w * taper, right, t * 0.85f),
                new Vector3(-w * taper, left, t * 0.85f),
                false);
        }

        private static float Flat(Vector3 offset)
        {
            offset.y = 0f;
            return offset.magnitude;
        }
    }
}
