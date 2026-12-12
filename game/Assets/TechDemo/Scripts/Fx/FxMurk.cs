using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxMurk
    {
        private const int Regions = WorldLayout.RegionCount;
        private const float BodyLifeMin = 18f;
        private const float BodyLifeMax = 26f;
        private const float BankLifeMin = 15f;
        private const float BankLifeMax = 22f;
        private const float BodyLow = 0.9f;
        private const float BodyHigh = 2.6f;
        private const float BankLow = 1.1f;
        private const float BankHigh = 3.6f;
        private const float BodySizeMin = 7f;
        private const float BodySizeMax = 12f;
        private const float BankSizeMin = 6f;
        private const float BankSizeMax = 10.5f;
        private const float BankDepth = 9f;
        private const float WindMin = 0.12f;
        private const float WindMax = 0.32f;
        private const float CampMargin = 3f;
        private const float SideSpill = 4f;
        private const float BankClearShare = 0.55f;
        private const float BurnBehind = 3f;
        private const int MaxEmitPerFrame = 4;

        private readonly ParticleSystem[] _bodies = new ParticleSystem[Regions];
        private readonly ParticleSystem[] _banks = new ParticleSystem[Regions];
        private readonly float[] _amount = new float[Regions];
        private readonly float[] _target = new float[Regions];
        private readonly float[] _bodyBudget = new float[Regions];
        private readonly float[] _bankBudget = new float[Regions];
        private readonly bool[] _cleared = new bool[Regions];
        private readonly bool[] _waveDone = new bool[Regions];
        private readonly ParticleSystem.Particle[] _buffer;
        private readonly SeededRandom _random;
        private readonly int _bodyCount;
        private readonly int _bankCount;
        private readonly float _bodyAlpha;
        private readonly float _bankAlpha;
        private readonly float _dissolveSeconds;
        private readonly float _clearInner;
        private readonly float _clearOuter;
        private readonly float _clearFloor;
        private readonly float _fogBlend;
        private readonly float _nightDim;

        public FxMurk(Transform parent, FxMaterials materials, SeededRandom random, int bodyCount, int bankCount, float bodyAlpha, float bankAlpha, float dissolveSeconds, float clearInner, float clearOuter, float clearFloor, float fogBlend, float nightDim)
        {
            _random = random;
            _bodyCount = Mathf.Max(0, bodyCount);
            _bankCount = Mathf.Max(0, bankCount);
            _bodyAlpha = Mathf.Clamp01(bodyAlpha);
            _bankAlpha = Mathf.Clamp01(bankAlpha);
            _dissolveSeconds = Mathf.Max(0.1f, dissolveSeconds);
            _clearInner = Mathf.Max(0f, clearInner);
            _clearOuter = Mathf.Max(_clearInner + 0.1f, clearOuter);
            _clearFloor = Mathf.Clamp01(clearFloor);
            _fogBlend = Mathf.Clamp01(fogBlend);
            _nightDim = Mathf.Clamp01(nightDim);
            var bodyMax = Mathf.Max(8, _bodyCount * 3 / 2);
            var bankMax = Mathf.Max(8, _bankCount * 3 / 2);
            _buffer = new ParticleSystem.Particle[Mathf.Max(bodyMax, bankMax)];
            var root = FxParticles.Root(parent, "Murk");
            var material = materials.Get(FxMaterialKind.Haze);
            for (var r = 0; r < Regions; r++)
            {
                _amount[r] = 1f;
                _target[r] = 1f;
                _bodies[r] = Layer(root, "Murk Body", material, bodyMax, true);
                if (r > 0)
                {
                    _banks[r] = Layer(root, "Murk Bank", material, bankMax, false);
                }
            }

            root.gameObject.SetActive(true);
            Prewarm();
        }

        public float Amount(int region)
        {
            return region >= 0 && region < Regions ? _amount[region] : 0f;
        }

        public float AmountAt(float z)
        {
            return _amount[WorldLayout.RegionAt(new Vector3(0f, 0f, z))];
        }

        public void SetTarget(int region, float amount)
        {
            if (region < 0 || region >= Regions)
            {
                return;
            }

            _target[region] = Mathf.Clamp01(amount);
        }

        public void Tick(Vector3 focus, float deltaTime, float realDeltaTime, float night, Color fog, FxCleanseWave wave)
        {
            var dim = Mathf.Lerp(1f, _nightDim, night);
            var body = Shade(FxPalette.MurkBrown, fog, dim);
            var bank = Shade(FxPalette.MurkDeep, fog, dim);
            for (var r = 0; r < Regions; r++)
            {
                var burning = false;
                var done = false;
                var origin = Vector3.zero;
                var radius = 0f;
                if (wave != null)
                {
                    burning = wave.Front(r, out origin, out radius, out done);
                }

                if (done && !_waveDone[r])
                {
                    _waveDone[r] = true;
                    _target[r] = 0f;
                }
                else if (!done)
                {
                    _waveDone[r] = false;
                }

                _amount[r] = Mathf.MoveTowards(_amount[r], _target[r], realDeltaTime / _dissolveSeconds);
                if (_amount[r] <= 0f && _target[r] <= 0f)
                {
                    if (!_cleared[r])
                    {
                        _cleared[r] = true;
                        _bodies[r].Clear(false);
                        if (_banks[r] != null)
                        {
                            _banks[r].Clear(false);
                        }
                    }

                    continue;
                }

                _cleared[r] = false;
                if (_target[r] > 0f && !burning)
                {
                    Feed(r, deltaTime);
                }

                var a = _amount[r];
                var shown = a * a * (3f - 2f * a);
                Paint(_bodies[r], body, _bodyAlpha * shown, focus, _clearInner, _clearOuter, burning, origin, radius);
                if (_banks[r] != null)
                {
                    Paint(_banks[r], bank, _bankAlpha * shown, focus, _clearInner * BankClearShare, _clearOuter * BankClearShare, burning, origin, radius);
                }
            }
        }

        private static ParticleSystem Layer(Transform root, string name, Material material, int max, bool flat)
        {
            var system = FxParticles.Layer(root, name, material, max, 5f);
            FxParticles.Loop(system, 0f);
            FxParticles.Grow(system, 0.85f, 1.15f);
            FxParticles.Spin(system, 0.04f);
            FxParticles.Colors(system, FxParticles.Fade(Color.white, 0.18f, 0.72f));
            if (flat)
            {
                FxParticles.Flat(system);
            }

            FxParticles.Sort(system, flat ? 320f : 260f);
            return system;
        }

        private void Prewarm()
        {
            var clear = new Color32(0, 0, 0, 0);
            for (var r = 0; r < Regions; r++)
            {
                _bodies[r].Play(false);
                for (var i = 0; i < _bodyCount; i++)
                {
                    EmitBody(r, clear);
                }

                FxParticles.Age(_bodies[r], _buffer, 0.1f, 1f, _random);
                if (_banks[r] == null)
                {
                    continue;
                }

                _banks[r].Play(false);
                for (var i = 0; i < _bankCount; i++)
                {
                    EmitBank(r, clear);
                }

                FxParticles.Age(_banks[r], _buffer, 0.1f, 1f, _random);
            }
        }

        private void Feed(int region, float deltaTime)
        {
            var clear = new Color32(0, 0, 0, 0);
            _bodyBudget[region] += _bodyCount / ((BodyLifeMin + BodyLifeMax) * 0.5f) * deltaTime;
            var emitted = 0;
            while (_bodyBudget[region] >= 1f && emitted < MaxEmitPerFrame)
            {
                _bodyBudget[region] -= 1f;
                emitted++;
                EmitBody(region, clear);
            }

            if (_banks[region] == null)
            {
                return;
            }

            _bankBudget[region] += _bankCount / ((BankLifeMin + BankLifeMax) * 0.5f) * deltaTime;
            emitted = 0;
            while (_bankBudget[region] >= 1f && emitted < MaxEmitPerFrame)
            {
                _bankBudget[region] -= 1f;
                emitted++;
                EmitBank(region, clear);
            }
        }

        private void EmitBody(int region, Color32 color)
        {
            var minZ = WorldLayout.RegionMinZ(region) + 0.5f;
            var maxZ = WorldLayout.RegionMaxZ(region) - 0.5f;
            var half = WorldLayout.Width * 0.5f;
            var keepOut = WorldLayout.CampRadius + CampMargin;
            for (var attempt = 0; attempt < 4; attempt++)
            {
                var x = _random.Range(-half - SideSpill, half);
                var z = _random.Range(minZ, maxZ);
                var dx = x - WorldLayout.Camp.x;
                var dz = z - WorldLayout.Camp.z;
                if (dx * dx + dz * dz < keepOut * keepOut)
                {
                    continue;
                }

                var position = new Vector3(x, _random.Range(BodyLow, BodyHigh), z);
                var velocity = new Vector3(_random.Range(WindMin, WindMax), 0f, _random.Range(-0.05f, 0.05f));
                FxParticles.Emit(_bodies[region], position, velocity, _random.Range(BodySizeMin, BodySizeMax), _random.Range(BodyLifeMin, BodyLifeMax), color);
                return;
            }
        }

        private void EmitBank(int region, Color32 color)
        {
            var half = WorldLayout.Width * 0.5f;
            var depth = _random.Value();
            var z = WorldLayout.WallZ(region - 1) + 0.4f + BankDepth * depth * depth;
            var position = new Vector3(_random.Range(-half - SideSpill, half), _random.Range(BankLow, BankHigh), z);
            var velocity = new Vector3(_random.Range(WindMin, WindMax) * 0.8f, 0f, _random.Range(-0.03f, 0.03f));
            FxParticles.Emit(_banks[region], position, velocity, _random.Range(BankSizeMin, BankSizeMax), _random.Range(BankLifeMin, BankLifeMax), color);
        }

        private void Paint(ParticleSystem system, Color color, float alpha, Vector3 focus, float inner, float outer, bool burning, Vector3 origin, float radius)
        {
            var count = system.GetParticles(_buffer);
            if (count == 0)
            {
                return;
            }

            var red = FxParticles.Byte(color.r);
            var green = FxParticles.Byte(color.g);
            var blue = FxParticles.Byte(color.b);
            for (var i = 0; i < count; i++)
            {
                var position = _buffer[i].position;
                var dx = position.x - focus.x;
                var dz = position.z - focus.z;
                var clear = Mathf.Lerp(_clearFloor, 1f, FxParticles.Smooth(inner, outer, Mathf.Sqrt(dx * dx + dz * dz)));
                var burn = 1f;
                if (burning)
                {
                    var bx = position.x - origin.x;
                    var bz = position.z - origin.z;
                    burn = 1f - FxParticles.Smooth(-1f, BurnBehind, radius - Mathf.Sqrt(bx * bx + bz * bz));
                }

                var grain = 0.72f + 0.28f * ((_buffer[i].randomSeed & 255u) / 255f);
                _buffer[i].startColor = new Color32(red, green, blue, FxParticles.Byte(alpha * clear * burn * grain));
            }

            system.SetParticles(_buffer, count);
        }

        private Color Shade(Color color, Color fog, float dim)
        {
            var mixed = Color.Lerp(color, fog, _fogBlend);
            return new Color(mixed.r * dim, mixed.g * dim, mixed.b * dim, 1f);
        }
    }
}
