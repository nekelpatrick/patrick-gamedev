using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal sealed class FxMeshSlots
    {
        private readonly Transform[] _transforms;
        private readonly MeshRenderer[] _renderers;
        private readonly Mesh[] _meshes;
        private readonly Vector2[] _baseUvs;
        private readonly Vector2[] _uvs;
        private readonly Vector3[] _scales;
        private readonly float[] _age;
        private readonly float[] _delay;
        private readonly float[] _duration;
        private readonly float[] _intensity;
        private readonly bool[] _active;
        private readonly bool _column;
        private readonly Color _tint;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private int _cursor;

        public FxMeshSlots(Transform parent, string name, Mesh template, Material material, int count, bool column, FxMaterials owner, Color tint)
        {
            count = Mathf.Max(1, count);
            _column = column;
            _tint = tint;
            _transforms = new Transform[count];
            _renderers = new MeshRenderer[count];
            _meshes = new Mesh[count];
            _scales = new Vector3[count];
            _age = new float[count];
            _delay = new float[count];
            _duration = new float[count];
            _intensity = new float[count];
            _active = new bool[count];
            _baseUvs = template.uv;
            _uvs = new Vector2[_baseUvs.Length];
            for (var i = 0; i < count; i++)
            {
                var host = new GameObject(name);
                host.transform.SetParent(parent, false);
                var mesh = Object.Instantiate(template);
                mesh.name = template.name;
                mesh.MarkDynamic();
                owner.Own(mesh);
                host.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = host.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.enabled = false;
                _transforms[i] = host.transform;
                _renderers[i] = renderer;
                _meshes[i] = mesh;
            }
        }

        public void Spawn(Vector3 position, Quaternion rotation, Vector3 scale, float delay, float duration, float intensity)
        {
            var index = Free();
            _transforms[index].SetPositionAndRotation(position, rotation);
            _transforms[index].localScale = scale;
            _scales[index] = scale;
            _age[index] = 0f;
            _delay[index] = Mathf.Max(0f, delay);
            _duration[index] = Mathf.Max(0.02f, duration);
            _intensity[index] = intensity;
            _active[index] = true;
            _renderers[index].enabled = false;
        }

        public void Tick(float deltaTime)
        {
            for (var i = 0; i < _active.Length; i++)
            {
                if (!_active[i])
                {
                    continue;
                }

                _age[i] += deltaTime;
                var local = _age[i] - _delay[i];
                if (local < 0f)
                {
                    continue;
                }

                var t = local / _duration[i];
                if (t >= 1f)
                {
                    _active[i] = false;
                    _renderers[i].enabled = false;
                    continue;
                }

                float alpha;
                if (_column)
                {
                    alpha = Mathf.Clamp01(t / 0.08f) * (1f - Smooth(0.55f, 1f, t));
                    var grow = Mathf.Lerp(0.35f, 1f, Smooth(0f, 0.18f, t));
                    var scale = _scales[i];
                    _transforms[i].localScale = new Vector3(scale.x * grow, scale.y, scale.z * grow);
                    WriteUvs(i, 0f, 1.5f, -local * 1.7f);
                }
                else
                {
                    var eased = 1f - (1f - t) * (1f - t) * (1f - t);
                    alpha = 1f - Smooth(0.5f, 1f, t);
                    _transforms[i].localScale = _scales[i] * (0.92f + 0.14f * eased);
                    WriteUvs(i, 1f - eased * 1.3f, 1f, 0f);
                }

                var level = _intensity[i];
                _block.SetVector(FxMaterials.TintId, new Vector4(_tint.r * level, _tint.g * level, _tint.b * level, alpha));
                _renderers[i].SetPropertyBlock(_block);
                _renderers[i].enabled = true;
            }
        }

        private void WriteUvs(int slot, float offsetU, float scaleV, float offsetV)
        {
            for (var i = 0; i < _baseUvs.Length; i++)
            {
                var uv = _baseUvs[i];
                _uvs[i] = new Vector2(uv.x + offsetU, uv.y * scaleV + offsetV);
            }

            _meshes[slot].SetUVs(0, _uvs);
        }

        private int Free()
        {
            for (var n = 0; n < _active.Length; n++)
            {
                var index = (_cursor + n) % _active.Length;
                if (!_active[index])
                {
                    _cursor = (index + 1) % _active.Length;
                    return index;
                }
            }

            var next = _cursor;
            _cursor = (_cursor + 1) % _active.Length;
            return next;
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
