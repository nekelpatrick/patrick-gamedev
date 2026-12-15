using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxGoldStream
    {
        private const int Capacity = 256;
        private const float BurstTime = 0.2f;
        private const float MaxAge = 3f;
        private const float TrailEvery = 0.04f;
        private const float ChestHeight = 1.1f;

        private static readonly Color32 MoteColor = new Color32(224, 172, 92, 255);
        private static readonly Color32 SparkleColor = new Color32(214, 150, 70, 255);

        private readonly FxMote[] _motes = new FxMote[Capacity];
        private readonly ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[Capacity];
        private readonly Action<int>[] _pending = new Action<int>[Capacity];
        private readonly int[] _pendingValues = new int[Capacity];
        private readonly ParticleSystem _render;
        private readonly ParticleSystem _sparkle;
        private readonly SeededRandom _random;
        private int _pendingCount;
        private int _cursor;
        private int _rendered;

        public FxGoldStream(Transform parent, FxMaterials materials, SeededRandom random)
        {
            _random = random;
            var root = FxParticles.Root(parent, "Gold Stream");
            _render = FxParticles.Layer(root, "Motes", materials.Get(FxMaterialKind.Ember, 3f), Capacity, 5f);
            FxParticles.Loop(_render, 0f);
            FxParticles.Stretch(_render, 0.012f, 1f);
            FxParticles.Sort(_render, -60f);

            _sparkle = FxParticles.Layer(root, "Sparkle", materials.Get(FxMaterialKind.Additive, 4f), 512, 5f);
            FxParticles.Loop(_sparkle, 0f);
            FxParticles.Start(_sparkle, 0.25f, 0.5f, 0f, 0f, 0.04f, 0.08f);
            FxParticles.Colors(_sparkle, FxParticles.Cool(FxPalette.GoldPale, FxPalette.Gold, FxPalette.Ember, 0.4f));
            FxParticles.Grow(_sparkle, 1f, 0.2f);
            FxParticles.Gravity(_sparkle, -0.15f);
            FxParticles.Sort(_sparkle, -50f);

            root.gameObject.SetActive(true);
            _render.Play(false);
            _sparkle.Play(false);
        }

        public void Launch(Vector3 from, Transform target, int count, Action<int> arrived)
        {
            if (count <= 0)
            {
                return;
            }

            if (from.y < 0.5f)
            {
                from.y = 0.9f;
            }

            var motes = MoteSplit.Motes(count);
            for (var n = 0; n < motes; n++)
            {
                var index = Free();
                if (_motes[index].Alive)
                {
                    Land(index);
                }

                var spread = _random.InsideUnitCircle();
                var direction = new Vector3(spread.x, _random.Range(0.55f, 1.1f), spread.y).normalized;
                ref var mote = ref _motes[index];
                mote.Position = from + new Vector3(spread.x * 0.25f, _random.Range(-0.1f, 0.3f), spread.y * 0.25f);
                mote.Velocity = direction * _random.Range(3.5f, 7.5f);
                mote.Age = 0f;
                mote.Size = _random.Range(0.045f, 0.075f);
                mote.Trail = _random.Range(0f, TrailEvery);
                mote.Value = MoteSplit.Share(count, motes, n);
                mote.Target = target;
                mote.Arrived = arrived;
                mote.Alive = true;
            }
        }

        public void Tick(float deltaTime)
        {
            Flush();
            var count = 0;
            for (var i = 0; i < Capacity; i++)
            {
                if (!_motes[i].Alive)
                {
                    continue;
                }

                if (Advance(ref _motes[i], deltaTime))
                {
                    Land(i);
                    continue;
                }

                ref var mote = ref _motes[i];
                mote.Trail -= deltaTime;
                if (mote.Trail <= 0f)
                {
                    mote.Trail += TrailEvery;
                    Sparkle(mote.Position, mote.Velocity * -0.08f, 1);
                }

                _particles[count] = new ParticleSystem.Particle
                {
                    position = mote.Position,
                    velocity = mote.Velocity,
                    startSize = mote.Size,
                    startColor = MoteColor,
                    startLifetime = 100f,
                    remainingLifetime = 100f,
                    randomSeed = (uint)(i + 1)
                };
                count++;
            }

            if (count > 0 || _rendered > 0)
            {
                _render.SetParticles(_particles, count);
                _rendered = count;
            }

            Flush();
        }

        private bool Advance(ref FxMote mote, float deltaTime)
        {
            mote.Age += deltaTime;
            if (mote.Target == null)
            {
                return true;
            }

            if (mote.Age < BurstTime)
            {
                mote.Velocity *= Mathf.Exp(-3.5f * deltaTime);
                mote.Velocity.y -= 3f * deltaTime;
                mote.Position += mote.Velocity * deltaTime;
                return false;
            }

            var goal = mote.Target.position + Vector3.up * ChestHeight;
            var toGoal = goal - mote.Position;
            var distance = toGoal.magnitude;
            var homing = Mathf.Clamp01((mote.Age - BurstTime) / 0.9f);
            var speed = Mathf.Lerp(7f, 26f, homing);
            if (distance < 0.35f + speed * deltaTime || mote.Age > MaxAge)
            {
                mote.Position = goal;
                return true;
            }

            var desired = toGoal * (speed / distance);
            var gain = Mathf.Lerp(5f, 16f, homing);
            mote.Velocity = Vector3.Lerp(mote.Velocity, desired, 1f - Mathf.Exp(-gain * deltaTime));
            mote.Position += mote.Velocity * deltaTime;
            return false;
        }

        private void Land(int index)
        {
            ref var mote = ref _motes[index];
            mote.Alive = false;
            Sparkle(mote.Position, Vector3.zero, 3);
            var callback = mote.Arrived;
            mote.Arrived = null;
            mote.Target = null;
            if (callback == null)
            {
                return;
            }

            if (_pendingCount < _pending.Length)
            {
                _pending[_pendingCount] = callback;
                _pendingValues[_pendingCount] = mote.Value;
                _pendingCount++;
            }
            else
            {
                callback(mote.Value);
            }
        }

        private void Flush()
        {
            for (var i = 0; i < _pendingCount; i++)
            {
                var callback = _pending[i];
                _pending[i] = null;
                callback(_pendingValues[i]);
            }

            _pendingCount = 0;
        }

        private void Sparkle(Vector3 position, Vector3 velocity, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var jitter = _random.InsideUnitCircle();
                var emit = new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = velocity + new Vector3(jitter.x, _random.Range(0.2f, 1.2f), jitter.y) * (count > 1 ? 1.6f : 0.3f),
                    startColor = SparkleColor,
                    applyShapeToPosition = false
                };
                _sparkle.Emit(emit, 1);
            }
        }

        private int Free()
        {
            for (var n = 0; n < Capacity; n++)
            {
                var index = (_cursor + n) % Capacity;
                if (!_motes[index].Alive)
                {
                    _cursor = (index + 1) % Capacity;
                    return index;
                }
            }

            var oldest = 0;
            var age = -1f;
            for (var i = 0; i < Capacity; i++)
            {
                if (_motes[i].Age > age)
                {
                    age = _motes[i].Age;
                    oldest = i;
                }
            }

            return oldest;
        }
    }
}
