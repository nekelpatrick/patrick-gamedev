using UnityEngine;

namespace TechDemo
{
    public sealed class SurvivorRescue
    {
        private readonly float _maxHealth;
        private readonly float _splitSeconds;
        private readonly float _kneelSeconds;
        private readonly float _riseSeconds;
        private readonly float _restSeconds;

        public SurvivorRescue(Vector2 center, float health, float hitRadius, float splitSeconds, float kneelSeconds, float riseSeconds, float restSeconds)
        {
            Center = center;
            _maxHealth = Mathf.Max(1f, health);
            HitRadius = Mathf.Max(0.1f, hitRadius);
            _splitSeconds = Mathf.Max(0.01f, splitSeconds);
            _kneelSeconds = Mathf.Max(0.01f, kneelSeconds);
            _riseSeconds = Mathf.Max(0.01f, riseSeconds);
            _restSeconds = Mathf.Max(0f, restSeconds);
            Health = _maxHealth;
            Stage = SurvivorStage.Held;
        }

        public Vector2 Center { get; }

        public float HitRadius { get; }

        public static bool FireTooClose(Vector2 fire, float fireRadius, Vector2 man, float clear)
        {
            float reach = Mathf.Max(0f, fireRadius) + Mathf.Max(0f, clear);
            return (fire - man).sqrMagnitude < reach * reach;
        }

        public SurvivorStage Stage { get; private set; }

        public float StageTime { get; private set; }

        public float Health { get; private set; }

        public float Health01 => Health / _maxHealth;

        public bool Held => Stage == SurvivorStage.Held;

        public bool Burned { get; private set; }

        public float Split01 => Stage == SurvivorStage.Splitting ? Mathf.Clamp01(StageTime / _splitSeconds) : (Stage == SurvivorStage.Held ? 0f : 1f);

        public float ReleaseSeconds => _splitSeconds + _kneelSeconds + _riseSeconds;

        public bool Releasing => Stage == SurvivorStage.Splitting || Stage == SurvivorStage.Kneeling || Stage == SurvivorStage.Rising;

        public float Release01
        {
            get
            {
                switch (Stage)
                {
                    case SurvivorStage.Splitting:
                        return Mathf.Clamp01(StageTime / ReleaseSeconds);
                    case SurvivorStage.Kneeling:
                        return Mathf.Clamp01((_splitSeconds + StageTime) / ReleaseSeconds);
                    case SurvivorStage.Rising:
                        return Mathf.Clamp01((_splitSeconds + _kneelSeconds + StageTime) / ReleaseSeconds);
                    default:
                        return -1f;
                }
            }
        }

        public float Kneel
        {
            get
            {
                switch (Stage)
                {
                    case SurvivorStage.Splitting:
                        return Smooth(StageTime / _splitSeconds) * 0.6f;
                    case SurvivorStage.Kneeling:
                        return Mathf.Lerp(0.6f, 1f, Smooth(StageTime / (_kneelSeconds * 0.35f)));
                    case SurvivorStage.Rising:
                        return 1f - Smooth(StageTime / _riseSeconds);
                    default:
                        return 0f;
                }
            }
        }

        public bool Strike(Vector2 origin, Vector2 facing, float reach, float arc, float damage)
        {
            if (!Held || damage <= 0f || !InArc(origin, facing, reach, arc, Center, HitRadius))
            {
                return false;
            }
            Wound(damage, false);
            return true;
        }

        public bool Burn(Vector2 point, float radius, float damage)
        {
            if (!Held || damage <= 0f)
            {
                return false;
            }
            var reach = radius + HitRadius;
            if ((point - Center).sqrMagnitude > reach * reach)
            {
                return false;
            }
            Wound(damage, true);
            return true;
        }

        public bool Release()
        {
            if (!Held)
            {
                return false;
            }
            Free();
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (Stage == SurvivorStage.Held || Stage == SurvivorStage.Gone || deltaTime <= 0f)
            {
                return false;
            }
            StageTime += deltaTime;
            switch (Stage)
            {
                case SurvivorStage.Splitting:
                    return Advance(_splitSeconds, SurvivorStage.Kneeling);
                case SurvivorStage.Kneeling:
                    return Advance(_kneelSeconds, SurvivorStage.Rising);
                case SurvivorStage.Rising:
                    return Advance(_riseSeconds, SurvivorStage.Walking);
                case SurvivorStage.Resting:
                    return Advance(_restSeconds, SurvivorStage.Leaving);
                default:
                    return false;
            }
        }

        public bool Arrive()
        {
            if (Stage != SurvivorStage.Walking)
            {
                return false;
            }
            Enter(SurvivorStage.Resting);
            return true;
        }

        public bool Depart()
        {
            if (Stage != SurvivorStage.Leaving)
            {
                return false;
            }
            Enter(SurvivorStage.Gone);
            return true;
        }

        public static bool InArc(Vector2 origin, Vector2 facing, float reach, float arc, Vector2 center, float radius)
        {
            var offset = center - origin;
            var distance = offset.magnitude;
            if (distance > reach + radius)
            {
                return false;
            }
            if (distance <= radius)
            {
                return true;
            }
            var toward = offset / distance;
            return Vector2.Dot(toward, facing) >= Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad);
        }

        private void Wound(float damage, bool fire)
        {
            Health = Mathf.Max(0f, Health - damage);
            if (Health > 0f)
            {
                return;
            }
            Burned = fire;
            Free();
        }

        private void Free()
        {
            Health = 0f;
            Enter(SurvivorStage.Splitting);
        }

        private bool Advance(float seconds, SurvivorStage next)
        {
            if (StageTime < seconds)
            {
                return false;
            }
            Enter(next);
            return true;
        }

        private void Enter(SurvivorStage stage)
        {
            Stage = stage;
            StageTime = 0f;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static bool Hidden(float side, float ahead, float radius, float depth, float width)
        {
            return ahead > 0f && ahead < depth && Mathf.Abs(side) < radius + width;
        }
    }
}
