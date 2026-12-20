using UnityEngine;

namespace Slice
{
    [CreateAssetMenu(menuName = "Slice/Tuning")]
    public sealed class SliceTuning : ScriptableObject
    {
        [SerializeField] private UnitStats _hero = new UnitStats(170f, 5.6f, 900f, 34f, 2.4f, 130f, 0.44f, 0.16f, 0.03f, 6f, 0f);
        [SerializeField] private UnitStats _soldier = new UnitStats(90f, 5.2f, 720f, 16f, 2.1f, 100f, 0.8f, 0.36f, 0.4f, 3f, 0.3f);
        [SerializeField] private UnitStats _skeleton = new UnitStats(44f, 2.8f, 540f, 12f, 1.9f, 80f, 1.05f, 0.58f, 0.8f, 2.5f, 0.42f);
        [SerializeField] private float _dashSpeed = 17f;
        [SerializeField] private float _dashTime = 0.17f;
        [SerializeField] private float _dashCooldown = 0.55f;
        [SerializeField] private float _mouthHealth = 3000f;
        [SerializeField] private float _mouthRadius = 2.2f;
        [SerializeField] private float _spawnInterval = 1.1f;
        [SerializeField] private float _spawnIntervalLate = 0.6f;
        [SerializeField] private int _maxAlive = 18;
        [SerializeField] private int _openingBurst = 8;
        [SerializeField] private float _spawnRiseTime = 1.2f;
        [SerializeField] private float _hitStop = 0.055f;
        [SerializeField] private float _shakeOnHit = 0.22f;
        [SerializeField] private float _shakeOnHurt = 0.35f;
        [SerializeField] private float _healPerKill = 1f;
        [SerializeField] private float _corpseSinkDelay = 2.2f;
        [SerializeField] private float _corpseSinkTime = 1.4f;
        [SerializeField] private float _soldierLeash = 7f;
        [SerializeField] private float _soldierAggro = 7f;
        [SerializeField] private float _skeletonAggro = 40f;
        [SerializeField] private float _separation = 1.15f;
        [SerializeField] private float _dawnTime = 5f;
        [SerializeField] private int _poolSize = 24;
        [SerializeField] private Unit[] _blightMix;

        public float DashSpeed => _dashSpeed;
        public float DashTime => _dashTime;
        public float DashCooldown => _dashCooldown;
        public float MouthHealth => _mouthHealth;
        public float MouthRadius => _mouthRadius;
        public float SpawnInterval => _spawnInterval;
        public float SpawnIntervalLate => _spawnIntervalLate;
        public int MaxAlive => _maxAlive;
        public int OpeningBurst => _openingBurst;
        public float SpawnRiseTime => _spawnRiseTime;
        public float HitStop => _hitStop;
        public float ShakeOnHit => _shakeOnHit;
        public float ShakeOnHurt => _shakeOnHurt;
        public float HealPerKill => _healPerKill;
        public float CorpseSinkDelay => _corpseSinkDelay;
        public float CorpseSinkTime => _corpseSinkTime;
        public float SoldierLeash => _soldierLeash;
        public float SoldierAggro => _soldierAggro;
        public float SkeletonAggro => _skeletonAggro;
        public float Separation => _separation;
        public float DawnTime => _dawnTime;
        public int PoolSize => _poolSize;
        public Unit[] BlightMix => _blightMix;

        public UnitStats For(UnitRole role)
        {
            switch (role)
            {
                case UnitRole.Hero:
                    return _hero;
                case UnitRole.Soldier:
                    return _soldier;
                default:
                    return _skeleton;
            }
        }
    }
}