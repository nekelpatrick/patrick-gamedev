using System;
using UnityEngine;

namespace TechDemo
{
    [Serializable]
    public sealed class CystWallTuning
    {
        public const int HoldSlots = 9;

        [SerializeField] private float _quietSeconds = 2.5f;
        [SerializeField] private float _pulseSeconds = 1.2f;
        [SerializeField] private int _hitsToBreak = 24;
        [SerializeField] private int _hitsPerWall = 6;
        [SerializeField] private int _defenderCap = 8;
        [SerializeField] private int _pulseDefenders = 2;
        [SerializeField] private float _firstDefender = 3f;
        [SerializeField] private float _defenderEvery = 6f;
        [SerializeField] private float _defenderRange = 26f;
        [SerializeField] private float _glanceShove = 1f;
        [SerializeField] private float _glanceStagger = 0.4f;
        [SerializeField] private float _landHitstop = 0.06f;
        [SerializeField] private float _hitRadius = 1.3f;
        [SerializeField] private float _engageRange = 11f;
        [SerializeField] private float _lessonRange = 15f;
        [SerializeField] private float _passDelay = 0.7f;
        [SerializeField] private float _holdDepth = 1.45f;
        [SerializeField] private float _holdSpacing = 1.15f;
        [SerializeField] private float _rowGap = 1.3f;

        public float QuietSeconds => _quietSeconds;

        public float PulseSeconds => _pulseSeconds;

        public int DefenderCap => _defenderCap;

        public int PulseDefenders => _pulseDefenders;

        public float GlanceShove => _glanceShove;

        public float GlanceStagger => _glanceStagger;

        public float LandHitstop => _landHitstop;

        public float GlanceKnockSpeed => StageRing.ShoveSpeed(_glanceShove, Roster.GroundFriction);

        public float FirstDefender => _firstDefender;

        public float DefenderEvery => _defenderEvery;

        public float DefenderRange => _defenderRange;

        public float HitRadius => _hitRadius;

        public float EngageRange => _engageRange;

        public float LessonRange => _lessonRange;

        public float PassDelay => _passDelay;

        public float HoldDepth => _holdDepth;

        public float HoldSpacing => _holdSpacing;

        public float RowGap => _rowGap;

        public int HitsToBreak(int wall)
        {
            return Mathf.Max(1, _hitsToBreak + _hitsPerWall * Mathf.Max(0, wall));
        }

        public CystWallState NewState(int wall)
        {
            return new CystWallState(new CystPulse(_quietSeconds, _pulseSeconds), HitsToBreak(wall), _defenderCap, _firstDefender, _defenderEvery, _pulseDefenders);
        }
    }
}
