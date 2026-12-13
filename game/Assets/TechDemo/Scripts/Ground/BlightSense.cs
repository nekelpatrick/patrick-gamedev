using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    internal sealed class BlightSense
    {
        public const int LivingSlots = 32;
        public const int FireSlots = 8;
        public const int MouthSlots = 4;
        public const int FrontSlots = 4;
        private const float Never = -1000f;

        private static readonly int ClockId = Shader.PropertyToID("_BlightClock");
        private static readonly int TimingId = Shader.PropertyToID("_BlightTiming");
        private static readonly int BeatId = Shader.PropertyToID("_BlightBeat");
        private static readonly int SenseId = Shader.PropertyToID("_BlightSense");
        private static readonly int LivingId = Shader.PropertyToID("_BlightLiving");
        private static readonly int FireId = Shader.PropertyToID("_BlightFire");
        private static readonly int MouthsId = Shader.PropertyToID("_BlightMouths");
        private static readonly int FrontsId = Shader.PropertyToID("_BlightFronts");
        private static readonly int HeaveId = Shader.PropertyToID("_BlightHeave");
        private static readonly int GloomId = Shader.PropertyToID("_BlightGloom");
        private static readonly int GloomTintId = Shader.PropertyToID("_BlightGloomTint");
        private static readonly int GloomFleshId = Shader.PropertyToID("_BlightGloomFlesh");

        private readonly Vector4[] _living = new Vector4[LivingSlots];
        private readonly Vector4[] _fire = new Vector4[FireSlots];
        private readonly Vector4[] _mouths = new Vector4[MouthSlots];
        private readonly Vector4[] _fronts = new Vector4[FrontSlots];
        private readonly float _range;
        private readonly float _flinchReach;
        private int _livingCount;
        private int _nextFire;
        private float _gloom = 1f;

        public BlightSense(float range, float flinchReach)
        {
            _range = Mathf.Max(0.5f, range);
            _flinchReach = Mathf.Max(0.5f, flinchReach);
            for (var i = 0; i < FireSlots; i++)
            {
                _fire[i] = new Vector4(0f, 0f, 0f, Never);
            }
        }

        public int LivingCount => _livingCount;

        public Vector4 Fire(int index)
        {
            return _fire[index];
        }

        public void Track(List<Unit> units)
        {
            _livingCount = 0;
            if (units == null)
            {
                return;
            }
            for (var i = 0; i < units.Count && _livingCount < LivingSlots; i++)
            {
                var unit = units[i];
                if (unit == null || !unit.Alive || unit.Team != Team.Order)
                {
                    continue;
                }
                _living[_livingCount++] = new Vector4(unit.Position.x, unit.Position.y, 0f, 0f);
            }
        }

        public void Burn(Vector3 center, float radius, float time)
        {
            _fire[_nextFire] = new Vector4(center.x, center.z, Mathf.Max(0.1f, radius), time);
            _nextFire = (_nextFire + 1) % FireSlots;
        }

        public void SetMouth(int index, Vector3 center, float radius, float glow)
        {
            if (index >= 0 && index < MouthSlots)
            {
                _mouths[index] = new Vector4(center.x, center.z, radius, glow);
            }
        }

        public void SetFront(int index, Vector4 ring, float strength)
        {
            if (index >= 0 && index < FrontSlots)
            {
                _fronts[index] = strength > 0f ? new Vector4(ring.x, ring.y, ring.z, strength) : Vector4.zero;
            }
        }

        public float Gloom => _gloom;

        public void SetGloom(float strength)
        {
            _gloom = Mathf.Clamp01(strength);
        }

        public void Push(float time)
        {
            var tint = AldeiaGloom.Cold;
            Shader.SetGlobalVector(HeaveId, new Vector4(BlightLife.HeaveCap, BlightLife.HeaveReach, 0f, 0f));
            Shader.SetGlobalVector(GloomId, AldeiaGloom.Band(_gloom));
            Shader.SetGlobalVector(GloomTintId, new Vector4(tint.r, tint.g, tint.b, AldeiaGloom.GroundDarken));
            Shader.SetGlobalVector(GloomFleshId, new Vector4(AldeiaGloom.FleshDarken, 0f, 0f, 0f));
            Shader.SetGlobalVector(ClockId, new Vector4(time, BlightLife.BeatPeriod, BlightLife.BeatWavelength, BlightLife.BreathPeriod));
            Shader.SetGlobalVector(TimingId, new Vector4(BlightLife.SnapSeconds, BlightLife.RecoverSeconds, BlightLife.FlashDecay, BlightLife.DubStrength));
            Shader.SetGlobalVector(BeatId, new Vector4(BlightLife.LubPhase, BlightLife.LubWidth, BlightLife.DubPhase, BlightLife.DubWidth));
            Shader.SetGlobalVector(SenseId, new Vector4(_livingCount, _range, BlightLife.ReachShare, _flinchReach));
            Shader.SetGlobalVectorArray(LivingId, _living);
            Shader.SetGlobalVectorArray(FireId, _fire);
            Shader.SetGlobalVectorArray(MouthsId, _mouths);
            Shader.SetGlobalVectorArray(FrontsId, _fronts);
        }
    }
}
