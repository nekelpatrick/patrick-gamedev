using UnityEngine;

namespace TechDemo
{
    public sealed class ThornMass
    {
        private const int StateStanding = 0;
        private const int StateWaiting = 1;
        private const int StateCracking = 2;
        private const int StateSinking = 3;
        private const int StateDone = 4;
        private const float CrackSeconds = 0.36f;
        private const float SinkSeconds = 1.2f;

        private static MaterialPropertyBlock _ashBlock;

        private readonly ArenaKit _kit;
        private readonly GameObject _root;
        private readonly Transform _transform;
        private readonly Renderer _body;
        private readonly Vector3 _home;
        private readonly Quaternion _homeRotation;
        private readonly Collider _collider;
        private readonly Renderer _glow;
        private readonly Color _glowColor;
        private readonly Vector3 _extent;
        private readonly float _stump;
        private readonly float _seed;
        private readonly Vector3 _tilt;
        private readonly float _volume;
        private readonly float _crumbleScale;
        private int _state;
        private float _time;
        private bool _secondBurst;
        private int _blockFrom;
        private int _blockTo;
        private bool _growth;
        private float _pulseDistance;

        private ThornMass(ArenaKit kit, GameObject root, Collider collider, Renderer glow, Color glowColor, Vector3 extent, float stump, float volume, float crumbleScale)
        {
            _crumbleScale = crumbleScale;
            _kit = kit;
            _root = root;
            _transform = root.transform;
            _body = root.GetComponent<MeshRenderer>();
            if (_body != null && !BlightMaterials.Living(_body.sharedMaterial))
            {
                _body = null;
            }
            _home = _transform.position;
            _homeRotation = _transform.rotation;
            _collider = collider;
            _glow = glow;
            _glowColor = glowColor;
            _extent = extent;
            _stump = Mathf.Clamp01(stump);
            _volume = volume;
            _seed = kit.Range(0f, 100f);
            _tilt = new Vector3(kit.Range(-9f, 9f), kit.Range(-14f, 14f), kit.Range(-9f, 9f));
        }

        public Vector3 Center => _home;

        public bool Crumbled => _state != StateStanding;

        public bool Settled => _state == StateDone;

        public static ThornMass Create(ArenaKit kit, string name, Transform parent, Vector3 foot, Mesh mesh, Material[] materials, Vector3 extent, float stump, Mesh glowMesh, Color glowColor, bool collider, float volume, float crumbleScale)
        {
            var host = kit.Piece(name, parent, foot, Quaternion.identity, mesh, materials, true, false);
            Collider box = null;
            if (collider)
            {
                var shape = host.AddComponent<BoxCollider>();
                shape.center = new Vector3(0f, extent.y * 0.4f, 0f);
                shape.size = new Vector3(extent.x * 1.8f, extent.y * 0.8f, extent.z * 1.6f);
                box = shape;
            }
            Renderer glow = null;
            if (glowMesh != null)
            {
                glow = kit.GlowMesh(name + " Embers", host.transform, glowMesh, glowColor);
            }
            var mass = new ThornMass(kit, host, box, glow, glowColor, extent, stump, volume, crumbleScale);
            kit.Masses.Add(mass);
            return mass;
        }

        public void SetBlocks(int from, int to)
        {
            _blockFrom = from;
            _blockTo = to;
        }

        public void MakeGrowth(float pulseDistance)
        {
            _growth = true;
            _pulseDistance = pulseDistance;
        }

        public void SetShadows(bool cast)
        {
            var body = _root.GetComponent<MeshRenderer>();
            if (body != null)
            {
                body.shadowCastingMode = cast ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void Crumble(float delay)
        {
            if (_state != StateStanding)
            {
                return;
            }
            _state = StateWaiting;
            _time = -Mathf.Max(0f, delay);
        }

        public void Tick(float deltaTime)
        {
            switch (_state)
            {
                case StateStanding:
                    if (_growth)
                    {
                        Throb();
                    }
                    break;
                case StateWaiting:
                    _time += deltaTime;
                    if (_time >= 0f)
                    {
                        BeginCrack();
                    }
                    break;
                case StateCracking:
                    _time += deltaTime;
                    Shake();
                    if (_time >= CrackSeconds)
                    {
                        BeginSink();
                    }
                    break;
                case StateSinking:
                    _time += deltaTime;
                    Sink();
                    break;
            }
        }

        private void Throb()
        {
            if (_glow == null)
            {
                return;
            }
            var beat = BlightLife.Wave(Time.time, _pulseDistance);
            _kit.Tint(_glow, _glowColor * (0.2f + 0.8f * beat));
        }

        private void BeginCrack()
        {
            _state = StateCracking;
            _time = 0f;
            var context = _kit.Context;
            if (context.Vfx != null)
            {
                context.Vfx.Play(_growth ? VfxKind.Dust : VfxKind.RustFlakes, _home + Vector3.up * (_extent.y * 0.5f), Vector3.up, Mathf.Max(_growth ? 0.6f : 1f, _extent.x * 0.6f));
            }
            if (context.Rust != null)
            {
                context.Rust.Scorch(_home, Mathf.Max(0.6f, Mathf.Max(_extent.x, _extent.z) * 0.8f));
            }
        }

        private void Ash(float amount)
        {
            if (_body == null)
            {
                return;
            }
            if (_ashBlock == null)
            {
                _ashBlock = new MaterialPropertyBlock();
            }
            _ashBlock.SetFloat(BlightMaterials.AshId, amount);
            _body.SetPropertyBlock(_ashBlock);
        }

        private void Shake()
        {
            var ramp = Mathf.Clamp01(_time / CrackSeconds);
            Ash(ramp * 0.55f);
            var amount = 0.03f + 0.06f * ramp;
            var offset = new Vector3(Mathf.Sin(_time * 71f + _seed), 0f, Mathf.Sin(_time * 53f + _seed * 1.7f)) * amount;
            var wobble = Quaternion.Euler(Mathf.Sin(_time * 47f + _seed) * 1.6f * ramp, 0f, Mathf.Sin(_time * 59f + _seed * 0.6f) * 1.6f * ramp);
            _transform.SetPositionAndRotation(_home + offset, _homeRotation * wobble);
        }

        private void BeginSink()
        {
            _state = StateSinking;
            _time = 0f;
            _secondBurst = false;
            if (_collider != null)
            {
                _collider.enabled = false;
            }
            if (_blockTo > _blockFrom)
            {
                _kit.Obstacles.Disable(_blockFrom, _blockTo);
            }
            var center = _home + Vector3.up * (_extent.y * 0.35f);
            if (_kit.Chunks != null && !_growth)
            {
                var count = Mathf.Clamp(Mathf.RoundToInt(_extent.x * _extent.y * 0.55f), 3, 5);
                _kit.Chunks.Burst(_home, new Vector3(_extent.x, _extent.y * 0.75f, _extent.z), count, 1f);
            }
            var context = _kit.Context;
            if (_crumbleScale > 0f && context.Vfx != null)
            {
                context.Vfx.Play(VfxKind.ThornCrumble, center, Vector3.up, _crumbleScale);
            }
            if (_volume > 0f && context.Audio != null)
            {
                context.Audio.Play(SfxKind.Crumble, center, _volume);
            }
        }

        private void Sink()
        {
            var t = Mathf.Clamp01(_time / SinkSeconds);
            var eased = t * t * (3f - 2f * t);
            var depth = _extent.y * (1f - _stump) * eased;
            var rotation = _homeRotation * Quaternion.Euler(_tilt * eased);
            _transform.SetPositionAndRotation(_home - Vector3.up * depth, rotation);
            Ash(0.55f + 0.45f * Mathf.Clamp01(t * 2f));
            if (_growth)
            {
                var shrink = 1f - 0.7f * eased;
                _transform.localScale = new Vector3(shrink, shrink, shrink);
            }
            if (_glow != null)
            {
                _kit.Tint(_glow, _glowColor * (1f - t));
            }
            if (!_secondBurst && t >= 0.45f)
            {
                _secondBurst = true;
                if (_kit.Chunks != null && !_growth)
                {
                    _kit.Chunks.Burst(_home, new Vector3(_extent.x * 0.8f, _extent.y * 0.4f, _extent.z * 0.8f), _crumbleScale > 0f ? 2 : 1, 0.7f);
                }
                var context = _kit.Context;
                if (context.Vfx != null)
                {
                    context.Vfx.Play(VfxKind.Dust, _home, Vector3.up, Mathf.Max(1f, _extent.x * 0.8f));
                }
            }
            if (t < 1f)
            {
                return;
            }
            _state = StateDone;
            if (_glow != null)
            {
                _glow.enabled = false;
            }
            if (_stump <= 0.001f)
            {
                _root.SetActive(false);
            }
        }
    }
}
