using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal sealed class ThreatMarks
    {
        private const int Capacity = 24;
        internal const float Below = 0.4f;
        internal const float Above = 1.3f;

        private static readonly int ThreatId = Shader.PropertyToID("_Threat");
        private static readonly int NightId = Shader.PropertyToID("_Night");

        private readonly ThreatArea[] _areas = new ThreatArea[Capacity];
        private readonly float[] _fills = new float[Capacity];
        private readonly Transform[] _marks = new Transform[Capacity];
        private readonly MeshFilter[] _meshes = new MeshFilter[Capacity];
        private readonly MeshRenderer[] _renderers = new MeshRenderer[Capacity];
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Mesh _disc;
        private readonly Mesh _lane;
        private int _count;
        private int _published;
        private int _shown;

        public ThreatMarks(GameMaterials materials, Transform parent)
        {
            _disc = Box("Threat Disc", -1f, -Below, Above);
            _lane = Box("Threat Lane", 0f, -Below, Above);
            var material = materials.Make(DemoPaths.ThreatScorchMaterial, null, Color.white, null);
            var root = new GameObject("Threat Marks").transform;
            root.SetParent(parent, false);
            for (var i = 0; i < Capacity; i++)
            {
                var host = new GameObject("Threat Mark");
                _marks[i] = host.transform;
                _marks[i].SetParent(root, false);
                _meshes[i] = host.AddComponent<MeshFilter>();
                var renderer = host.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;
                _renderers[i] = renderer;
            }
        }

        public void Begin()
        {
            _count = 0;
        }

        public void Add(in ThreatArea area, float fill)
        {
            var clamped = Mathf.Clamp01(fill);
            var slot = Slot(_fills, _count, Capacity, clamped);
            if (slot < 0)
            {
                return;
            }
            _areas[slot] = area;
            _fills[slot] = clamped;
            if (slot == _count)
            {
                _count++;
            }
        }

        internal static int Slot(float[] fills, int count, int capacity, float fill)
        {
            if (count < capacity)
            {
                return count;
            }
            var emptiest = 0;
            for (var i = 1; i < count; i++)
            {
                if (fills[i] < fills[emptiest])
                {
                    emptiest = i;
                }
            }
            return fills[emptiest] < fill ? emptiest : -1;
        }

        public void End(float night)
        {
            for (var i = 0; i < _count; i++)
            {
                Place(i, night);
            }
            for (var i = _count; i < _shown; i++)
            {
                _renderers[i].enabled = false;
            }
            _shown = _count;
            _published = _count;
        }

        public bool Threatened(Vector2 point, float pad, float minFill, out Vector2 away)
        {
            for (var i = 0; i < _published; i++)
            {
                if (_fills[i] >= minFill && _areas[i].Covers(point, pad))
                {
                    away = _areas[i].Away(point);
                    return true;
                }
            }
            away = Vector2.zero;
            return false;
        }

        public void Release()
        {
            Object.Destroy(_disc);
            Object.Destroy(_lane);
        }

        private void Place(int index, float night)
        {
            var area = _areas[index];
            var mark = _marks[index];
            var origin = new Vector3(area.Origin.x, 0f, area.Origin.y);
            if (area.IsLane)
            {
                var rotation = Quaternion.LookRotation(new Vector3(area.Direction.x, 0f, area.Direction.y), Vector3.up);
                mark.SetPositionAndRotation(origin, rotation);
                mark.localScale = new Vector3(Mathf.Max(0.01f, area.HalfWidth), 1f, Mathf.Max(0.01f, area.Size));
                Swap(_meshes[index], _lane);
            }
            else
            {
                var radius = Mathf.Max(0.01f, area.Size);
                mark.SetPositionAndRotation(origin, Quaternion.identity);
                mark.localScale = new Vector3(radius, 1f, radius);
                Swap(_meshes[index], _disc);
            }
            var renderer = _renderers[index];
            _block.SetVector(ThreatId, new Vector4(_fills[index], area.IsLane ? 1f : 0f, area.Size, area.HalfWidth));
            _block.SetFloat(NightId, night);
            renderer.SetPropertyBlock(_block);
            if (index >= _shown)
            {
                renderer.enabled = true;
            }
        }

        private static void Swap(MeshFilter filter, Mesh mesh)
        {
            if (filter.sharedMesh != mesh)
            {
                filter.sharedMesh = mesh;
            }
        }

        internal static Mesh Box(string name, float near, float bottom, float top)
        {
            var mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = new[]
            {
                new Vector3(-1f, bottom, near),
                new Vector3(1f, bottom, near),
                new Vector3(1f, top, near),
                new Vector3(-1f, top, near),
                new Vector3(-1f, bottom, 1f),
                new Vector3(1f, bottom, 1f),
                new Vector3(1f, top, 1f),
                new Vector3(-1f, top, 1f)
            };
            mesh.triangles = new[]
            {
                0, 3, 2, 0, 2, 1,
                5, 6, 7, 5, 7, 4,
                4, 7, 3, 4, 3, 0,
                1, 2, 6, 1, 6, 5,
                3, 7, 6, 3, 6, 2,
                0, 1, 5, 0, 5, 4
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
