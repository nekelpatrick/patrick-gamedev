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

        [Header("Hero input")]
        [SerializeField] private float _inputBuffer = 0.22f;
        [SerializeField] private float _autoAimRange = 3.4f;
        [SerializeField] private float _pilotEngage = 9f;
        [SerializeField] private float _pilotDashDistance = 6f;
        [SerializeField] private float _pilotDashCooldown = 2.5f;

        [Header("Commander's combo")]
        [SerializeField] private ComboStep[] _combo =
        {
            new ComboStep(30f, 2.4f, 120f, 0.42f, 0.16f, 0.03f, 4.5f, 1f, 0.55f, 0.05f, 0.18f),
            new ComboStep(30f, 2.4f, 120f, 0.42f, 0.16f, 0.03f, 4.5f, 1f, 0.55f, 0.05f, 0.18f),
            new ComboStep(62f, 2.8f, 170f, 0.62f, 0.28f, 0.12f, 10f, 2.2f, 0.9f, 0.11f, 0.4f)
        };
        [SerializeField] private float _comboWindow = 0.35f;
        [SerializeField] private float _lungeStopShort = 1.3f;
        [SerializeField] private float _hurtHitStop = 0.04f;
        [SerializeField] private float _hitHeight = 1.1f;
        [SerializeField] private float _hitInset = 0.25f;
        [SerializeField] private float _whiffLunge = 0.5f;
        [SerializeField] private float _mouthHitRadius = 0.6f;
        [SerializeField] private float _mouthHitHeight = 0.3f;

        [Header("Order rings under the living")]
        [SerializeField] private Color _heroRing = new Color(0.8f, 0.78f, 0.7f, 0.38f);
        [SerializeField] private Color _soldierRing = new Color(0.45f, 0.55f, 0.65f, 0.28f);
        [SerializeField] private float _ringRadius = 0.75f;
        [SerializeField] private float _ringWidth = 0.12f;
        [SerializeField] private float _ringLift = 0.03f;

        [Header("Undead attack tell")]
        [SerializeField] private Color _tellColor = new Color(0.22f, 0.035f, 0.012f, 1f);
        [SerializeField] private float _enemyLunge = 0.3f;

        [Header("Brains")]
        [SerializeField] private float _soldierThink = 0.25f;
        [SerializeField] private float _soldierThinkJitter = 0.1f;
        [SerializeField] private float _soldierSlotTolerance = 0.8f;
        [SerializeField] private Vector3[] _formation = { new Vector3(-2.1f, 0f, -0.4f), new Vector3(2.1f, 0f, -0.4f), new Vector3(0f, 0f, 2.3f) };
        [SerializeField] private float _skeletonThink = 0.35f;
        [SerializeField] private float _skeletonThinkJitter = 0.15f;

        [Header("Mouth")]
        [SerializeField] private float _firstSpawnDelay = 2.5f;
        [SerializeField] private float _openingBurstRing = 3.5f;
        [SerializeField] private float _spawnRing = 2.7f;
        [SerializeField] private float _spawnSpread = 75f;
        [SerializeField] private float _mouthGlow = 3f;
        [SerializeField] private float _mouthHurtGlow = 5f;
        [SerializeField] private float _mouthHurtTime = 0.08f;
        [SerializeField] private float _mouthPulseDepth = 0.28f;
        [SerializeField] private float _mouthPulseRate = 2.6f;

        [Header("Hit and death")]
        [SerializeField] private Color _flashColor = new Color(0.22f, 0.1f, 0.06f, 1f);
        [SerializeField] private float _flashTime = 0.1f;
        [SerializeField] private float _corpseSinkDepth = 1.6f;
        [SerializeField] private float _hitStopScale = 0.06f;
        [SerializeField] private float _shakeOnDeath = 0.6f;
        [SerializeField] private float _shakeOnWin = 0.8f;

        [Header("Camera")]
        [SerializeField] private Vector3 _cameraOffset = new Vector3(0f, 11.5f, -8f);
        [SerializeField] private float _cameraFov = 38f;
        [SerializeField] private float _cameraLookHeight = 1f;
        [SerializeField] private float _cameraSmooth = 0.16f;
        [SerializeField] private float _maxShake = 0.35f;
        [SerializeField] private float _traumaDecay = 1.8f;
        [SerializeField] private float _shakeFrequency = 31f;

        [Header("Torches")]
        [SerializeField] private float _torchIntensity = 6f;
        [SerializeField] private float _torchFlickerDepth = 0.22f;
        [SerializeField] private float _torchFlickerRate = 7f;

        [Header("Commander's lantern")]
        [SerializeField] private Color _lanternColor = new Color(1f, 0.8f, 0.58f);
        [SerializeField] private float _lanternIntensity = 28f;
        [SerializeField] private float _lanternRange = 10f;
        [SerializeField] private float _lanternHeight = 6f;

        [Header("Night and dawn")]
        [SerializeField] private Color _nightSunColor = new Color(0.62f, 0.7f, 0.95f);
        [SerializeField] private float _nightSunIntensity = 0.95f;
        [SerializeField] private Vector3 _nightSunEuler = new Vector3(52f, -35f, 0f);
        [SerializeField] private Color _dawnSunColor = new Color(1f, 0.78f, 0.55f);
        [SerializeField] private float _dawnSunIntensity = 1.35f;
        [SerializeField] private Vector3 _dawnSunEuler = new Vector3(24f, -60f, 0f);
        [SerializeField] private Color _nightSky = new Color(0.2f, 0.23f, 0.31f);
        [SerializeField] private Color _nightEquator = new Color(0.13f, 0.13f, 0.16f);
        [SerializeField] private Color _nightGround = new Color(0.05f, 0.05f, 0.05f);
        [SerializeField] private Color _dawnSky = new Color(0.42f, 0.46f, 0.55f);
        [SerializeField] private Color _dawnEquator = new Color(0.36f, 0.31f, 0.27f);
        [SerializeField] private Color _dawnGround = new Color(0.12f, 0.1f, 0.08f);
        [SerializeField] private Color _nightFog = new Color(0.05f, 0.055f, 0.07f);
        [SerializeField] private Color _dawnFog = new Color(0.45f, 0.42f, 0.4f);
        [SerializeField] private float _nightFogDensity = 0.02f;
        [SerializeField] private float _dawnFogDensity = 0.008f;

        [Header("HUD")]
        [SerializeField] private float _hintTime = 12f;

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

        public float InputBuffer => _inputBuffer;
        public float AutoAimRange => _autoAimRange;
        public float PilotEngage => _pilotEngage;
        public float PilotDashDistance => _pilotDashDistance;
        public float PilotDashCooldown => _pilotDashCooldown;
        public float SoldierThink => _soldierThink;
        public float SoldierThinkJitter => _soldierThinkJitter;
        public float SoldierSlotTolerance => _soldierSlotTolerance;
        public bool HasFormation => _formation != null && _formation.Length > 0;
        public Vector3 FormationSlot(int index) => HasFormation ? _formation[index % _formation.Length] : Vector3.zero;
        public int ComboLength => _combo == null ? 0 : _combo.Length;
        public ComboStep Combo(int index) => _combo[index % _combo.Length];
        public float ComboWindow => _comboWindow;
        public float LungeStopShort => _lungeStopShort;
        public float HurtHitStop => _hurtHitStop;
        public float HitHeight => _hitHeight;
        public float HitInset => _hitInset;
        public float WhiffLunge => _whiffLunge;
        public float MouthHitRadius => _mouthHitRadius;
        public float MouthHitHeight => _mouthHitHeight;
        public Color HeroRing => _heroRing;
        public Color SoldierRing => _soldierRing;
        public float RingRadius => _ringRadius;
        public float RingWidth => _ringWidth;
        public float RingLift => _ringLift;
        public Color TellColor => _tellColor;
        public float EnemyLunge => _enemyLunge;
        public float SkeletonThink => _skeletonThink;
        public float SkeletonThinkJitter => _skeletonThinkJitter;
        public float FirstSpawnDelay => _firstSpawnDelay;
        public float OpeningBurstRing => _openingBurstRing;
        public float SpawnRing => _spawnRing;
        public float SpawnSpread => _spawnSpread;
        public float MouthGlow => _mouthGlow;
        public float MouthHurtGlow => _mouthHurtGlow;
        public float MouthHurtTime => _mouthHurtTime;
        public float MouthPulseDepth => _mouthPulseDepth;
        public float MouthPulseRate => _mouthPulseRate;
        public Color FlashColor => _flashColor;
        public float FlashTime => _flashTime;
        public float CorpseSinkDepth => _corpseSinkDepth;
        public float HitStopScale => _hitStopScale;
        public float ShakeOnDeath => _shakeOnDeath;
        public float ShakeOnWin => _shakeOnWin;
        public Vector3 CameraOffset => _cameraOffset;
        public float CameraFov => _cameraFov;
        public float CameraLookHeight => _cameraLookHeight;
        public float CameraSmooth => _cameraSmooth;
        public float MaxShake => _maxShake;
        public float TraumaDecay => _traumaDecay;
        public float ShakeFrequency => _shakeFrequency;
        public float TorchIntensity => _torchIntensity;
        public float TorchFlickerDepth => _torchFlickerDepth;
        public float TorchFlickerRate => _torchFlickerRate;
        public Color LanternColor => _lanternColor;
        public float LanternIntensity => _lanternIntensity;
        public float LanternRange => _lanternRange;
        public float LanternHeight => _lanternHeight;
        public Color NightSunColor => _nightSunColor;
        public float NightSunIntensity => _nightSunIntensity;
        public Vector3 NightSunEuler => _nightSunEuler;
        public Color DawnSunColor => _dawnSunColor;
        public float DawnSunIntensity => _dawnSunIntensity;
        public Vector3 DawnSunEuler => _dawnSunEuler;
        public Color NightSky => _nightSky;
        public Color NightEquator => _nightEquator;
        public Color NightGround => _nightGround;
        public Color DawnSky => _dawnSky;
        public Color DawnEquator => _dawnEquator;
        public Color DawnGround => _dawnGround;
        public Color NightFog => _nightFog;
        public Color DawnFog => _dawnFog;
        public float NightFogDensity => _nightFogDensity;
        public float DawnFogDensity => _dawnFogDensity;
        public float HintTime => _hintTime;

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
