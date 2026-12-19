using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Prototype
{
    [DefaultExecutionOrder(-100)]
    public class GameController : MonoBehaviour
    {
        private const string TechDemoScene = "TechDemo";
        private const string SliceScene = "Slice";
        private const string WorldName = "World";
        private const float RecruitScale = 0.7f;
        private const float EnemyScale = 0.8f;
        private const float BruteScale = 1.3f;
        private const float NodeCoreSize = 1.2f;
        private const float TendrilHalfWidth = 0.6f;
        private const float BurstSeconds = 0.35f;
        private const int HordeSpawnPerFrame = 200;
        private const int RecruitCacheStart = 256;
        private const float AutopilotRadius = 7f;
        private const float AutopilotTurnSpeed = 0.35f;
        private const int SparkCapacity = 768;
        private const float SparkScale = 0.16f;
        private const int NumberCapacity = 48;
        private const float RingSeconds = 0.45f;
        private const float PurgeRadius = 7f;
        private const float PurgeKnock = 18f;
        private const float FireKnock = 14f;
        private const float HitSoundGap = 0.045f;
        private const float PickupSoundGap = 0.035f;
        private const float LeaderHitGap = 0.35f;
        private const int SfxVoices = 16;
        private const float HudRefreshSeconds = 0.1f;
        private const int Terca = 2;
        private const int Sexta = 3;
        private const int Noa = 4;
        private const int Vesperas = 5;
        private const float BannerSeconds = 3f;
        private const float WaveSeconds = 1.6f;
        private const float WaveRadius = 34f;
        private const float EndDelaySeconds = 1.6f;
        private const float AtalaiaHealInterval = 0.5f;
        private const float MarkerMargin = 0.9f;
        private const float MarkerScale = 0.6f;
        private const float DeliverSeconds = 1.6f;
        private const float DeliverRetrySeconds = 6f;
        private const float WoundedFraction = 0.5f;
        private const float TollGap = 0.6f;
        private const int EruptAttempts = 6;
        private const int MouthMarkerCount = 8;
        private const int CardCount = 3;
        private const int KindCount = 4;
        private const float LampScale = 0.38f;
        private const float CardInputDelay = 0.4f;
        private const float AutopilotPickSeconds = 1.2f;
        private const float CommanderOutlineScale = 1.24f;
        private const float CarroccioScale = 1.3f;
        private const float CarroccioRadius = 0.65f;
        private const float CarroccioSpeedShare = 0.5f;
        private const float CarrySpeed = 6f;
        private const float CarryArrival = 0.05f;
        private const float ReviveRadius = 3f;
        private const int CarroccioOrder = 9;
        private static readonly Vector2 CarroccioStart = new Vector2(0f, -2.5f);
        private static readonly Vector2 CarryOffset = new Vector2(0f, -1.3f);
        private static readonly Vector3 LampOffset = new Vector3(0.42f, 0.42f, 0f);
        private static readonly float[] BellRatios = { 0.5f, 1f, 2f, 2.4f, 3f, 4f };
        private static readonly float[] BellGains = { 0.45f, 1f, 0.7f, 0.5f, 0.35f, 0.25f };

        [Header("Leader")]
        [SerializeField] private float _leaderSpeed = 5f;
        [SerializeField] private float _leaderMaxHealth = 30f;
        [SerializeField] private float _reviveSeconds = 10f;
        [SerializeField] private float _reviveFraction = 0.5f;
        [SerializeField] private float _reviveGrace = 2f;
        [SerializeField] private float _carroccioMaxHealth = 120f;
        [SerializeField] private float _carroccioKeep = 2.5f;
        [SerializeField] private float _lightBase = 4f;
        [SerializeField] private float _lightPerLantern = 0.6f;
        [SerializeField] private float _smiteDamage = 3f;
        [SerializeField] private float _smiteRange = 1.6f;
        [SerializeField] private float _smiteCooldown = 0.5f;
        [SerializeField] private float _consecrateDamage = 14f;
        [SerializeField] private float _consecrateRadius = 4.5f;
        [SerializeField] private float _consecrateCooldown = 8f;

        [Header("Enemies")]
        [SerializeField] private float _enemySpeed = 2.2f;
        [SerializeField] private float _enemyHealth = 4f;
        [SerializeField] private float _enemyHealthPerMinute = 3f;
        [SerializeField] private float _enemyContactDamage = 1f;
        [SerializeField] private float _spawnIntervalStart = 1.2f;
        [SerializeField] private float _spawnIntervalMin = 0.25f;
        [SerializeField] private float _spawnRampSeconds = 300f;
        [SerializeField] private float _spawnRadius = 14f;
        [SerializeField] private int _bruteEvery = 6;
        [SerializeField] private float _spacingScale = 1.1f;

        [Header("Corruption")]
        [SerializeField] private float _nodeInterval = 25f;
        [SerializeField] private int _maxNodes = 10;
        [SerializeField] private float _nodeHealth = 40f;
        [SerializeField] private float _nodeHealthPerMinute = 10f;
        [SerializeField] private float _nodeMaxRadius = 6f;
        [SerializeField] private float _nodeGrowthPerSecond = 0.3f;
        [SerializeField] private float _nodeEmitInterval = 5f;
        [SerializeField] private float _nodeSeedInterval = 18f;
        [SerializeField] private float _corruptedSpeedMultiplier = 1.35f;
        [SerializeField] private int _nodeXp = 5;

        [Header("Day")]
        [SerializeField] private float[] _hourSeconds = { 45f, 60f, 90f, 90f, 90f };
        [SerializeField] private int _regionMouths = 8;
        [SerializeField] private float _sextaFireScale = 1.5f;
        [SerializeField] private float _noaEruptionScale = 0.6f;
        [SerializeField] private float _noaGrowthScale = 1.5f;

        [Header("Atalaia")]
        [SerializeField] private Vector2 _atalaiaOffset = new Vector2(12f, 7f);
        [SerializeField] private float _relightRange = 2f;
        [SerializeField] private float _relightSeconds = 3f;
        [SerializeField] private float _cleanRadius = 6.5f;
        [SerializeField] private float _atalaiaHeal = 0.75f;
        [SerializeField] private float _deliverChance = 0.6f;

        [Header("Progression")]
        [SerializeField] private int _firstLevelXp = 5;
        [SerializeField] private int _xpPerLevelStep = 4;

        [Header("Sparks")]
        [SerializeField] private float _sparkMagnetRadius = 3f;

        [Header("Horde test")]
        [SerializeField] private int _hordeSize;
        [SerializeField] private int _armySize;
        [SerializeField] private bool _autopilot;

        private readonly List<Enemy> _enemies = new List<Enemy>(1024);
        private readonly Stack<Enemy> _enemyPool = new Stack<Enemy>(1024);
        private readonly List<CorruptionNode> _nodes = new List<CorruptionNode>(16);
        private readonly List<Recruit> _recruits = new List<Recruit>(64);
        private readonly int[] _armyCounts = new int[KindCount];
        private readonly SpatialHash2D _hash = new SpatialHash2D(1f, 12, 4096);
        private readonly int[] _neighbors = new int[64];
        private readonly int[] _queryBuffer = new int[1024];
        private Vector2[] _recruitPositions = new Vector2[RecruitCacheStart];
        private readonly TraumaShake _shake = new TraumaShake(7f);
        private readonly PitchLadder _pickupLadder = new PitchLadder(0.6f, 12);
        private readonly string[] _hudText = new string[5];
        private readonly List<Vector2> _bodies = new List<Vector2>(64);
        private readonly SpriteRenderer[] _mouthMarkers = new SpriteRenderer[MouthMarkerCount];
        private readonly string[] _cardTitles = new string[CardCount];
        private readonly string[] _cardBodies = new string[CardCount];
        private readonly RecruitKind[] _cardKinds = new RecruitKind[CardCount];
        private readonly Hud _hud = new Hud();
        private readonly Stack<Bolt> _boltPool = new Stack<Bolt>(64);
        private readonly List<Enemy> _takenEnemies = new List<Enemy>(32);
        private readonly List<int> _takenGenerations = new List<int>(32);

        [System.NonSerialized] private bool _running;
        private Leader _leader;
        private Carroccio _carroccio;
        private Camera _camera;
        private Transform _world;
        private SpriteRenderer _burst;
        private string _cardHeader;
        private string _endText;
        private PhaseClock _day;
        private Atalaia _atalaia;
        private SpriteRenderer _marker;
        private SpriteRenderer _cartMarker;
        private SpriteRenderer _armyLight;
        private Sprite _emberSprite;
        private LightFilter _light;
        private float _armyLightRadius;
        private SpriteRenderer _wave;
        private static AudioClip _bellClip;
        private static AudioClip _pealClip;
        private static AudioClip _tollClip;
        private string _banner;
        private SparkField _sparks;
        private FloatingNumbers _numbers;
        private SpriteRenderer _ring;
        private SfxPlayer _sfx;
        private static AudioClip _hitClip;
        private static AudioClip _pickupClip;
        private static AudioClip _fireClip;
        private static AudioClip _boomClip;
        private static AudioClip _hurtClip;
        private static AudioClip _levelClip;
        private Vector3 _cameraFollow;
        private RunLog _events;
        private string _eventsPath;
        private Vector2 _leaderPosition;
        private Vector2 _carroccioPosition;
        private int _cachedRecruits;
        private float _elapsed;
        private float _spawnTimer;
        private float _nodeTimer;
        private float _consecrateTimer;
        private float _burstTimer;
        private float _ringTimer;
        private float _lastHitSound = -1f;
        private float _lastPickupSound = -1f;
        private float _lastLeaderHit = -1f;
        private float _hudRefreshAt;
        private float _bannerTimer;
        private float _waveTimer;
        private float _endTimer;
        private float _healTimer;
        private float _lastToll = -1f;
        private float _burstRadius;
        private int _hour;
        private int _mouthsSpawned;
        private int _fallen;
        private int _delivered;
        private int _takenTotal;
        private bool _won;
        private bool _dayOver;
        private float _smoothedDelta = 1f / 60f;
        private float _autopilotAngle;
        private int _level;
        private int _xp;
        private int _xpToNext;
        private int _kills;
        private int _purged;
        private int _emissions;
        private int _pendingLevelUps;
        private int _cardFocus = 1;
        private int _cardHover = -1;
        private float _cardsOpenedAt;
        private int _menuFrame = -1;
        private bool _gameOver;
        private bool _commanderDown;
        private float _downTimer;
        private float _lastCartHit = -1f;
        private bool _showStats;

        public Leader Leader => _leader;
        public Carroccio Carroccio => _carroccio;
        public float ArmyLightRadius => _armyLightRadius;
        public bool CommanderDown => _commanderDown;
        public bool GameOver => _gameOver;
        public bool IsPaused => _pendingLevelUps > 0 || _gameOver || _dayOver;
        public Atalaia Atalaia => _atalaia;
        public int Hour => _hour;
        public int DeliveredCount => _delivered;
        public int TakenCount => _takenTotal;
        public bool RegionWon => _won;
        public bool DayOver => _dayOver;
        public bool LevelUpPending => _pendingLevelUps > 0;
        public bool MenuClosedThisFrame => _menuFrame == Time.frameCount;
        public int FieldBodies => CountBodies(false);
        public int RestingBodies => CountBodies(true);
        public int PooledBolts => _boltPool.Count;
        public int MouthsToCome => Mathf.Max(0, _regionMouths - _mouthsSpawned);
        public float DeliverChance
        {
            get => _deliverChance;
            set => _deliverChance = Mathf.Clamp01(value);
        }
        public bool Autopilot => _autopilot;
        public bool PowerReady => _consecrateTimer <= 0f;
        public float LeaderSpeed => _leaderSpeed;
        public float SmiteDamage => _smiteDamage;
        public float SmiteRange => _smiteRange;
        public float SmiteCooldown => _smiteCooldown;
        public float CorruptedSpeedMultiplier => _corruptedSpeedMultiplier;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var active = SceneManager.GetActiveScene().name;
            if (active == TechDemoScene || active == SliceScene)
            {
                return;
            }
            if (CommandLine.Has("-night"))
            {
                NightController.Begin();
                return;
            }
            new GameObject("Game").AddComponent<GameController>();
        }

        public void GoToNight()
        {
            NightController.Begin(gameObject, _world != null ? _world.gameObject : null, FieldBodies);
        }

        private void Awake()
        {
            _hordeSize = CommandLine.Int("-horde", _hordeSize);
            _armySize = CommandLine.Int("-army", _armySize);
            useGUILayout = false;
            _autopilot = _autopilot || CommandLine.Has("-autopilot");
            TimeControl.Ensure();
            _eventsPath = CommandLine.Value("-events");
            if (!string.IsNullOrEmpty(_eventsPath))
            {
                _events = new RunLog();
                _events.Begin("events");
            }
            _numbers = new FloatingNumbers(NumberCapacity);
            BuildSounds();
        }

        private void OnDestroy()
        {
            TimeControl.Arbiter.SetPaused(this, false);
            if (_events != null)
            {
                _events.AppendTo(_eventsPath);
                _events = null;
            }
        }

        public void Restart()
        {
            ResetRun();
        }

        private void Mark(string eventName, float value = 0f)
        {
            if (_events != null)
            {
                _events.Mark(eventName, Time.unscaledTime, value);
            }
        }

        public Hostile FindNearestHostile(Vector2 position, float maxRange)
        {
            return NearestWithNodes(position, maxRange, _hash.Nearest(position, maxRange), false);
        }

        public Hostile FindNearestLitHostile(Vector2 position, float maxRange)
        {
            return NearestWithNodes(position, maxRange, _hash.Nearest(position, maxRange, ref _light), true);
        }

        public bool IsLit(Vector2 position)
        {
            return _light.Contains(position, 0f);
        }

        private Hostile NearestWithNodes(Vector2 position, float maxRange, int index, bool litOnly)
        {
            Hostile best = null;
            var bestSqr = maxRange * maxRange;
            if (index >= 0 && index < _enemies.Count)
            {
                best = _enemies[index];
                bestSqr = (_hash.PositionOf(index) - position).sqrMagnitude;
            }
            for (var i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (node.IsDead || (litOnly && !_light.Contains(node.Position, node.Radius)))
                {
                    continue;
                }
                var gap = Mathf.Max(0f, (node.Position - position).magnitude - node.Radius);
                if (gap * gap >= bestSqr)
                {
                    continue;
                }
                bestSqr = gap * gap;
                best = node;
            }
            return best;
        }

        public int DamageHostilesInRadius(Vector2 position, float radius, float damage, bool includeTaken = true)
        {
            var hits = 0;
            var found = _hash.Query(position, radius, _queryBuffer);
            for (var i = 0; i < found; i++)
            {
                var index = _queryBuffer[i];
                if (index >= _enemies.Count)
                {
                    continue;
                }
                var enemy = _enemies[index];
                if (enemy.IsDead)
                {
                    continue;
                }
                enemy.TakeDamage(damage);
                hits++;
            }
            for (var i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                var reach = radius + node.Radius;
                if (node.IsDead || (node.Position - position).sqrMagnitude > reach * reach)
                {
                    continue;
                }
                node.TakeDamage(damage);
                hits++;
            }
            if (!includeTaken)
            {
                return hits;
            }
            var radiusSqr = radius * radius;
            for (var i = 0; i < _takenEnemies.Count; i++)
            {
                var taken = _takenEnemies[i];
                if (taken.IsDead || taken.Generation != _takenGenerations[i] || (taken.Position - position).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                taken.TakeDamage(damage);
                hits++;
            }
            return hits;
        }

        public int HealAlliesInRadius(Vector2 position, float radius, float amount)
        {
            var radiusSqr = radius * radius;
            var healed = 0;
            if (_leader.IsHurt && ((Vector2)_leader.transform.position - position).sqrMagnitude <= radiusSqr)
            {
                _leader.Heal(amount);
                healed++;
            }
            for (var i = 0; i < _recruits.Count; i++)
            {
                var recruit = _recruits[i];
                if (!recruit.IsHurt || ((Vector2)recruit.transform.position - position).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                recruit.Heal(amount);
                healed++;
            }
            return healed;
        }

        public bool IsCorrupted(Vector2 position)
        {
            if (_atalaia != null && _atalaia.Contains(position))
            {
                return false;
            }
            for (var i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (node.IsDead)
                {
                    continue;
                }
                if ((node.Position - position).sqrMagnitude <= node.PatchRadius * node.PatchRadius)
                {
                    return true;
                }
                if (node.Linked && SqrDistanceToSegment(position, node.Position, node.LinkEnd) <= TendrilHalfWidth * TendrilHalfWidth)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryHitUnitAt(Vector2 position, float range, float damage)
        {
            if (_won)
            {
                return false;
            }
            var rangeSqr = range * range;
            if (!_leader.IsDead && (_leaderPosition - position).sqrMagnitude <= rangeSqr)
            {
                if (_hordeSize <= 0)
                {
                    _leader.TakeDamage(damage);
                }
                return true;
            }
            var cartReach = range + CarroccioRadius;
            if (!_carroccio.IsDead && (_carroccioPosition - position).sqrMagnitude <= cartReach * cartReach)
            {
                if (_hordeSize <= 0)
                {
                    _carroccio.TakeDamage(damage);
                }
                return true;
            }
            for (var i = 0; i < _cachedRecruits; i++)
            {
                var recruit = _recruits[i];
                if (recruit.IsDead || (_recruitPositions[i] - position).sqrMagnitude > rangeSqr)
                {
                    continue;
                }
                recruit.TakeDamage(damage);
                return true;
            }
            return false;
        }

        public Vector2 AutopilotMove(Vector2 position)
        {
            _autopilotAngle += AutopilotTurnSpeed * Time.deltaTime;
            var center = _atalaia != null ? _atalaia.Position : Vector2.zero;
            var radius = _atalaia != null && !_atalaia.IsLit ? 0f : AutopilotRadius;
            var target = center + new Vector2(Mathf.Cos(_autopilotAngle), Mathf.Sin(_autopilotAngle)) * radius;
            var toTarget = target - position;
            return toTarget.sqrMagnitude > 0.04f ? toTarget.normalized : Vector2.zero;
        }

        public void FireBolt(Vector2 from, Hostile target, float damage)
        {
            Bolt bolt;
            if (_boltPool.Count > 0)
            {
                bolt = _boltPool.Pop();
                bolt.transform.position = from;
                bolt.gameObject.SetActive(true);
            }
            else
            {
                bolt = CreateBody<Bolt>("Bolt", Shapes.Circle, Theme.BoltColor, from, 0.25f, 6);
            }
            bolt.Init(this, target, damage);
        }

        public void ReleaseBolt(Bolt bolt)
        {
            bolt.gameObject.SetActive(false);
            _boltPool.Push(bolt);
        }

        public void Consecrate(Vector2 position)
        {
            if (_consecrateTimer > 0f)
            {
                return;
            }
            _consecrateTimer = _consecrateCooldown;
            _burstRadius = _hour == Sexta ? _consecrateRadius * _sextaFireScale : _consecrateRadius;
            _burst.transform.position = position;
            _burst.enabled = true;
            _burstTimer = BurstSeconds;
            var hits = DamageHostilesInRadius(position, _burstRadius, _consecrateDamage);
            Mark("fire", hits);
            PushEnemies(position, _burstRadius, FireKnock);
            _shake.Add(0.35f);
            _sfx.Play(_fireClip, 0.8f);
            if (hits > 0)
            {
                TimeControl.Hitstop(0.05f);
            }
        }

        public CorruptionNode SpawnNode(Vector2 position, CorruptionNode parent)
        {
            var root = new GameObject(Theme.NodeName);
            root.transform.SetParent(_world, false);
            root.transform.position = position;
            var patch = CreateSprite(root.transform, "Patch", Shapes.Circle, Theme.CorruptionColor, -6);
            var core = CreateSprite(root.transform, "Core", Shapes.Circle, Theme.NodeColor, 12);
            core.transform.localScale = new Vector3(NodeCoreSize, NodeCoreSize, 1f);
            GameObject tendril = null;
            if (parent != null)
            {
                var link = parent.Position - position;
                tendril = CreateSprite(root.transform, "Tendril", Shapes.Square, Theme.CorruptionColor, -5).gameObject;
                tendril.transform.position = position + link * 0.5f;
                tendril.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(link.y, link.x) * Mathf.Rad2Deg);
                tendril.transform.localScale = new Vector3(link.magnitude, TendrilHalfWidth * 2f, 1f);
            }
            var node = root.AddComponent<CorruptionNode>();
            var health = _nodeHealth + _nodeHealthPerMinute * (_elapsed / 60f);
            var growth = _hour >= Noa ? _nodeGrowthPerSecond * _noaGrowthScale : _nodeGrowthPerSecond;
            node.Init(this, health, NodeCoreSize * 0.5f, patch.transform, core, tendril, parent, _nodeMaxRadius, growth, _nodeEmitInterval, _nodeSeedInterval);
            _nodes.Add(node);
            _mouthsSpawned++;
            Mark("node", _nodes.Count);
            return node;
        }

        public void EmitFromNode(CorruptionNode node)
        {
            _emissions++;
            var brute = _bruteEvery > 0 && _emissions % _bruteEvery == 0;
            SpawnEnemy(node.Position + Random.insideUnitCircle * node.PatchRadius, brute ? Theme.BruteColor : Theme.EnemyColor, CurrentEnemyHealth(), brute);
        }

        public void SeedFromNode(CorruptionNode node)
        {
            if (_won || _nodes.Count >= _maxNodes || !HasMouthsLeft())
            {
                return;
            }
            var position = node.Position + RandomDirection() * (_nodeMaxRadius * Random.Range(1.3f, 1.7f));
            if (InsideAtalaiaLight(position, _nodeMaxRadius * 0.5f))
            {
                return;
            }
            SpawnNode(position, node);
        }

        public void OnEnemyKilled(Enemy enemy)
        {
            _hash.Disable(enemy.HashIndex);
            _kills++;
            var brute = enemy.Spacing >= BruteScale;
            if (brute)
            {
                _shake.Add(0.1f);
            }
            var unpaid = _sparks.Burst(enemy.Position, _won ? 0 : 1, brute ? 6 : 3);
            if (unpaid > 0)
            {
                GainXp(unpaid);
            }
        }

        public void OnNodeKilled(CorruptionNode node)
        {
            _purged++;
            Mark("node_killed", _purged);
            var unpaid = _sparks.Burst(node.Position, _nodeXp, 12);
            if (unpaid > 0)
            {
                GainXp(unpaid);
            }
            _ring.transform.position = node.Position;
            _ring.enabled = true;
            _ringTimer = RingSeconds;
            PushEnemies(node.Position, PurgeRadius, PurgeKnock);
            _shake.Add(0.6f);
            TimeControl.Hitstop(0.09f);
            _sfx.Play(_boomClip);
        }

        public void ReportHit(Vector2 position, float amount)
        {
            _numbers.Add(position, amount);
            var now = Time.unscaledTime;
            if (now - _lastHitSound < HitSoundGap)
            {
                return;
            }
            _lastHitSound = now;
            _sfx.Play(_hitClip, 0.35f, Random.Range(0.85f, 1.15f));
        }

        public void OnLeaderHit(float amount)
        {
            Mark("leader_hit", amount);
            var now = Time.unscaledTime;
            if (now - _lastLeaderHit < LeaderHitGap)
            {
                return;
            }
            _lastLeaderHit = now;
            _shake.Add(Mathf.Min(0.4f, 0.15f + amount * 0.05f));
            TimeControl.Hitstop(0.05f);
            _sfx.Play(_hurtClip, 0.6f, Random.Range(0.95f, 1.05f));
        }

        public void OnRecruitKilled(Recruit recruit)
        {
            _armyCounts[(int)recruit.Kind]--;
            if (recruit.Kind == RecruitKind.Lantern)
            {
                UpdateArmyLight();
            }
            _fallen++;
            PlayToll();
            Vector2 position = recruit.transform.position;
            if (!IsCorrupted(position))
            {
                LeaveBody(position, recruit.Kind);
                return;
            }
            var taken = SpawnEnemy(position, Color.Lerp(Theme.RecruitColor(recruit.Kind), Theme.EnemyColor, 0.45f), recruit.MaxHealth, false, (int)recruit.Kind);
            _takenEnemies.Add(taken);
            _takenGenerations.Add(taken.Generation);
            _takenTotal++;
            ShowBanner(string.Format(Theme.TakenFormat, Theme.RecruitName(recruit.Kind)));
            Mark("taken", (int)recruit.Kind);
        }

        public void OnLeaderDied()
        {
            _commanderDown = true;
            _downTimer = _reviveSeconds;
            _shake.Add(0.6f);
            _sfx.Play(_bellClip, 0.8f, 0.6f);
            ShowBanner(Theme.CommanderFell);
            Mark("commander_down");
        }

        public void OnCarroccioHit(float amount)
        {
            Mark("carroccio_hit", amount);
            var now = Time.unscaledTime;
            if (now - _lastCartHit < LeaderHitGap)
            {
                return;
            }
            _lastCartHit = now;
            _shake.Add(0.12f);
            _sfx.Play(_hurtClip, 0.45f, Random.Range(0.6f, 0.7f));
        }

        public void OnCarroccioFell()
        {
            _gameOver = true;
            _endText = string.Format(Theme.CarroccioFellFormat, Theme.HourPhrases[Mathf.Min(_hour, Vesperas)], _kills, _purged);
            _shake.Add(0.8f);
            _sfx.Play(_bellClip, 0.9f, 0.5f);
            Mark("carroccio_fell");
            SyncPause();
        }

        private void Update()
        {
            if (!_running)
            {
                ResetRun();
            }
            _smoothedDelta = Mathf.Lerp(_smoothedDelta, Time.unscaledDeltaTime, 0.05f);
            CacheUnits();
            RebuildHash();
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                _showStats = !_showStats;
            }
            if (keyboard != null && keyboard.f4Key.wasPressedThisFrame && !_gameOver)
            {
                AdvanceHour();
            }
            if (keyboard != null && keyboard.f5Key.wasPressedThisFrame)
            {
                GoToNight();
                return;
            }
            if (_gameOver || _dayOver)
            {
                if (_dayOver && !_gameOver && NightPressed(keyboard, gamepad))
                {
                    GoToNight();
                    return;
                }
                if (RestartPressed(keyboard, gamepad))
                {
                    _menuFrame = Time.frameCount;
                    ResetRun();
                }
                return;
            }
            if (_pendingLevelUps > 0)
            {
                ReadCards(keyboard, gamepad);
                return;
            }
            var deltaTime = Time.deltaTime;
            _elapsed += deltaTime;
            TickDay(deltaTime);
            if (_dayOver)
            {
                return;
            }
            _consecrateTimer -= deltaTime;
            TickCarroccio(deltaTime);
            TickBurst();
            StepHorde(deltaTime);
            TickDeliverance();
            var gained = _sparks.Step(deltaTime, _leaderPosition);
            if (gained > 0)
            {
                PlayPickup();
                GainXp(gained);
            }
            _numbers.Step(deltaTime);
            TickRing(deltaTime);
            if (_won)
            {
                TickWave(deltaTime);
                return;
            }
            if (_hordeSize > 0 || _hour >= Terca)
            {
                _nodeTimer -= deltaTime;
                if (_nodeTimer <= 0f)
                {
                    _nodeTimer = _hour >= Noa ? _nodeInterval * _noaEruptionScale : _nodeInterval;
                    EruptNode();
                }
            }
            if (_hordeSize > 0)
            {
                TopUpHorde();
                return;
            }
            _spawnTimer -= deltaTime;
            if (_spawnTimer > 0f)
            {
                return;
            }
            SpawnWave();
            _spawnTimer = Mathf.Lerp(_spawnIntervalStart, _spawnIntervalMin, Mathf.Clamp01(_elapsed / _spawnRampSeconds));
        }

        private void LateUpdate()
        {
            if (!_running)
            {
                return;
            }
            Sweep();
            var target = _leader.transform.position;
            target.z = -10f;
            var unscaled = Time.unscaledDeltaTime;
            _cameraFollow = Vector3.Lerp(_cameraFollow, target, 1f - Mathf.Exp(-8f * unscaled));
            _shake.Tick(unscaled);
            var now = Time.unscaledTime;
            _camera.transform.SetPositionAndRotation(_cameraFollow + (Vector3)_shake.Offset(now), Quaternion.Euler(0f, 0f, _shake.Angle(now)));
            UpdateMarkers();
            RefreshHud();
        }

        private void RefreshHud()
        {
            var now = Time.unscaledTime;
            if (now < _hudRefreshAt)
            {
                return;
            }
            _hudRefreshAt = now + HudRefreshSeconds;
            var hour = Mathf.Min(_hour, Vesperas);
            var left = Mathf.CeilToInt(_day.RemainingInPhase);
            _hudText[0] = string.Format(Theme.HudFormat, Mathf.Max(0, Mathf.CeilToInt(_leader.Health)), _leaderMaxHealth, _level, _xp, _xpToNext, _kills, Theme.HourNames[hour], left / 60, left % 60, Mathf.Max(0, Mathf.CeilToInt(_carroccio.Health)), _carroccio.MaxHealth);
            _hudText[1] = $"{Theme.ArmyLabel}: {Theme.RecruitName(RecruitKind.Melee)} {_armyCounts[0]}   {Theme.RecruitName(RecruitKind.Ranged)} {_armyCounts[1]}   {Theme.RecruitName(RecruitKind.Aura)} {_armyCounts[2]}   {Theme.RecruitName(RecruitKind.Lantern)} {_armyCounts[3]}    {Theme.EnemiesLabel} {_enemies.Count}    {Theme.NodesLabel} {_nodes.Count} ({Theme.NodesClosedLabel} {_purged})";
            _hudText[2] = _gameOver || _dayOver ? null : _commanderDown ? string.Format(Theme.CommanderDownFormat, Mathf.CeilToInt(_downTimer)) : PowerText();
            _hudText[3] = _hordeSize > 0 ? null : string.Format(Theme.ObjectiveFormat, AtalaiaText(), OpenMouths(), Mathf.Max(0, _regionMouths - _mouthsSpawned));
            _hudText[4] = _showStats || _hordeSize > 0 ? string.Format(Theme.StatsFormat, 1f / Mathf.Max(0.0001f, _smoothedDelta), _smoothedDelta * 1000f, _enemies.Count) : null;
        }

        private string AtalaiaText()
        {
            if (_atalaia.IsLit)
            {
                return Theme.AtalaiaLit;
            }
            return _atalaia.Progress > 0f ? string.Format(Theme.AtalaiaProgressFormat, Mathf.RoundToInt(_atalaia.Progress * 100f)) : Theme.AtalaiaDark;
        }

        private void OnGUI()
        {
            if (!_running)
            {
                return;
            }
            _hud.EnsureStyles();
            _hud.DrawNumbers(_numbers, _camera);
            if (!_gameOver && !_dayOver)
            {
                if (!_commanderDown)
                {
                    _hud.DrawHealthBar(_camera, _leader.transform.position, _leader.Health / _leaderMaxHealth);
                }
                _hud.DrawHealthBar(_camera, _carroccio.transform.position, _carroccio.Health / _carroccio.MaxHealth);
            }
            _hud.DrawXpBar(_won ? 1f : (float)_xp / Mathf.Max(1, _xpToNext));
            _hud.DrawLines(_hudText);
            _hud.DrawFooter(Theme.Controls);
            if (_bannerTimer > 0f && _banner != null && !_gameOver && !_dayOver)
            {
                _hud.DrawBanner(_banner, Mathf.Clamp01(_bannerTimer));
            }
            if (_gameOver || _dayOver)
            {
                if (_endText != null)
                {
                    _hud.DrawEnd(_endText);
                }
                return;
            }
            if (_pendingLevelUps <= 0)
            {
                return;
            }
            var clicked = _hud.DrawCards(_cardHeader, _cardTitles, _cardBodies, _cardFocus, out _cardHover);
            if (clicked >= 0 && Time.unscaledTime - _cardsOpenedAt >= CardInputDelay)
            {
                ChooseCard(clicked);
            }
        }

        private string PowerText()
        {
            var text = _consecrateTimer > 0f
                ? string.Format(Theme.PowerCooldownFormat, Mathf.CeilToInt(_consecrateTimer))
                : Theme.PowerReady;
            if (IsCorrupted(_leader.transform.position))
            {
                text += "    " + Theme.CorruptedGround;
            }
            return text;
        }

        private void ResetRun()
        {
            _running = true;
            EnsureCamera();
            if (_world == null)
            {
                var stale = GameObject.Find(WorldName);
                if (stale != null)
                {
                    _world = stale.transform;
                }
            }
            if (_world != null)
            {
                _world.gameObject.SetActive(false);
                Destroy(_world.gameObject);
            }
            _world = new GameObject(WorldName).transform;
            _enemies.Clear();
            _enemyPool.Clear();
            _boltPool.Clear();
            _nodes.Clear();
            _recruits.Clear();
            _hash.Clear();
            for (var i = 0; i < _armyCounts.Length; i++)
            {
                _armyCounts[i] = 0;
            }
            _takenEnemies.Clear();
            _takenGenerations.Clear();
            _bodies.Clear();
            _endText = null;
            _cachedRecruits = 0;
            _leaderPosition = Vector2.zero;
            _elapsed = 0f;
            _spawnTimer = 1f;
            _nodeTimer = 0f;
            _day = new PhaseClock(_hourSeconds);
            _hour = 0;
            _mouthsSpawned = 0;
            _fallen = 0;
            _delivered = 0;
            _takenTotal = 0;
            _won = false;
            _dayOver = false;
            _waveTimer = 0f;
            _endTimer = 0f;
            _healTimer = 0f;
            _burstRadius = _consecrateRadius;
            _consecrateTimer = 0f;
            _burstTimer = 0f;
            _ringTimer = 0f;
            _hudRefreshAt = 0f;
            _autopilotAngle = 0f;
            _level = 1;
            _xp = 0;
            _xpToNext = _firstLevelXp;
            _kills = 0;
            _purged = 0;
            _emissions = 0;
            _pendingLevelUps = 0;
            _gameOver = false;
            _commanderDown = false;
            _downTimer = 0f;
            SyncPause();
            _shake.Clear();
            _pickupLadder.Reset();
            _numbers.Clear();
            _cameraFollow = new Vector3(0f, 0f, -10f);
            _emberSprite = Shapes.Embers;
            ScatterDecor();
            _burst = CreateSprite(_world, "Burst", Shapes.Circle, Theme.BurstColor, 8);
            _burst.enabled = false;
            _ring = CreateSprite(_world, "Ring", Shapes.Ring, Theme.RingColor, 8);
            _ring.enabled = false;
            _sparks = new SparkField(CreateSparks(), _sparkMagnetRadius);
            _wave = CreateSprite(_world, "Wave", Shapes.Ring, Theme.RingColor, 8);
            _wave.enabled = false;
            _atalaia = CreateAtalaia(_atalaiaOffset);
            _marker = CreateMarker(Theme.MarkerName, Theme.MarkerColor);
            _cartMarker = CreateMarker(Theme.CarroccioMarkerName, Theme.BannerColor);
            for (var i = 0; i < _mouthMarkers.Length; i++)
            {
                _mouthMarkers[i] = CreateMarker(Theme.MouthMarkerName, Theme.NodeColor);
            }
            ShowBanner(Theme.HourBanners[0]);
            _leader = CreateBody<Leader>(Theme.LeaderName, Shapes.Circle, Theme.LeaderColor, Vector2.zero, 1f, 10);
            _leader.Init(this, _leaderMaxHealth);
            DressCommander(_leader.transform);
            _carroccio = CreateBody<Carroccio>(Theme.CarroccioName, Shapes.Square, Theme.CarroccioColor, CarroccioStart, CarroccioScale, CarroccioOrder);
            _carroccio.Init(this, _carroccioMaxHealth);
            _carroccioPosition = CarroccioStart;
            DressCarroccio(_carroccio.transform);
            _armyLight = CreateSprite(_carroccio.transform, Theme.ArmyLightName, Shapes.Circle, Theme.ArmyLightColor, -5);
            UpdateArmyLight();
            SpawnRecruit(RecruitKind.Melee, Vector2.zero);
            SpawnRecruit(RecruitKind.Ranged, Vector2.zero);
            SpawnRecruit(RecruitKind.Aura, Vector2.zero);
            SpawnRecruit(RecruitKind.Lantern, Vector2.zero);
            for (var i = 0; i < _armySize; i++)
            {
                SpawnRecruit((RecruitKind)(i % KindCount), Random.insideUnitCircle * 4f);
            }
        }

        private void EnsureCamera()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                _camera = cameraObject.AddComponent<Camera>();
            }
            _camera.orthographic = true;
            _camera.orthographicSize = 9f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Theme.GroundColor;
            if (_camera.GetComponent<AudioListener>() == null)
            {
                _camera.gameObject.AddComponent<AudioListener>();
            }
        }

        private void CacheUnits()
        {
            _leaderPosition = _leader.transform.position;
            _carroccioPosition = _carroccio.transform.position;
            _light.Set(_carroccioPosition, _carroccio.IsDead ? 0f : _armyLightRadius, _atalaia.Position, _atalaia.IsLit ? _atalaia.CleanRadius : 0f);
            _cachedRecruits = _recruits.Count;
            for (var i = 0; i < _cachedRecruits; i++)
            {
                _recruitPositions[i] = _recruits[i].transform.position;
            }
        }

        private void RebuildHash()
        {
            _hash.Clear();
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                enemy.HashIndex = _hash.Insert(enemy.Position);
                if (enemy.IsDead || enemy.IsTaken)
                {
                    _hash.Disable(enemy.HashIndex);
                }
            }
        }

        private void StepHorde(float deltaTime)
        {
            var count = Mathf.Min(_hash.Count, _enemies.Count);
            for (var i = 0; i < count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead)
                {
                    continue;
                }
                var position = enemy.Position;
                enemy.SetLit(_light.Contains(position, 0f), _emberSprite);
                var correction = Steering2D.Separation(_hash, i, position, enemy.Spacing * _spacingScale, _neighbors);
                enemy.Step(deltaTime, ChaseTarget(position), correction, IsCorrupted(position));
            }
        }

        private void TopUpHorde()
        {
            var missing = Mathf.Min(_hordeSize - _enemies.Count, HordeSpawnPerFrame);
            var health = CurrentEnemyHealth();
            for (var i = 0; i < missing; i++)
            {
                _emissions++;
                var brute = _bruteEvery > 0 && _emissions % _bruteEvery == 0;
                var position = _leaderPosition + RandomDirection() * Random.Range(_spawnRadius, _spawnRadius + 10f);
                SpawnEnemy(position, brute ? Theme.BruteColor : Theme.EnemyColor, health, brute);
            }
        }

        private void GainXp(int amount)
        {
            if (_won)
            {
                return;
            }
            var before = _pendingLevelUps;
            _xp += amount;
            while (_xp >= _xpToNext)
            {
                _xp -= _xpToNext;
                _level++;
                Mark("level", _level);
                _xpToNext += _xpPerLevelStep;
                _pendingLevelUps++;
            }
            if (_pendingLevelUps > before)
            {
                if (before == 0)
                {
                    OpenCards();
                }
                _sfx.Play(_levelClip, 0.7f);
                SyncPause();
            }
        }

        private void TickCarroccio(float deltaTime)
        {
            _carroccio.Step(deltaTime, _commanderDown ? _carroccioPosition : _leaderPosition, _leaderSpeed * CarroccioSpeedShare, _carroccioKeep);
            if (!_commanderDown)
            {
                return;
            }
            var rest = _carroccioPosition + CarryOffset;
            var carried = Vector2.MoveTowards(_leaderPosition, rest, CarrySpeed * deltaTime);
            _leader.transform.position = carried;
            if ((carried - rest).sqrMagnitude > CarryArrival * CarryArrival)
            {
                return;
            }
            _downTimer -= deltaTime;
            if (_downTimer > 0f)
            {
                return;
            }
            _commanderDown = false;
            _leader.Revive(_leaderMaxHealth * _reviveFraction, _reviveGrace);
            PushEnemies(rest, ReviveRadius, PurgeKnock);
            ShowBanner(Theme.CommanderUp);
            Mark("commander_up");
        }

        private Vector2 ChaseTarget(Vector2 position)
        {
            if (_carroccio.IsDead)
            {
                return _leaderPosition;
            }
            if (_commanderDown)
            {
                return _carroccioPosition;
            }
            var toLeader = (_leaderPosition - position).sqrMagnitude;
            return toLeader <= (_carroccioPosition - position).sqrMagnitude ? _leaderPosition : _carroccioPosition;
        }

        private void TickBurst()
        {
            if (_burstTimer <= 0f)
            {
                return;
            }
            _burstTimer -= Time.deltaTime;
            var progress = 1f - Mathf.Clamp01(_burstTimer / BurstSeconds);
            var diameter = Mathf.Lerp(1f, _burstRadius * 2f, progress);
            _burst.transform.localScale = new Vector3(diameter, diameter, 1f);
            var color = Theme.BurstColor;
            color.a *= 1f - progress;
            _burst.color = color;
            if (_burstTimer <= 0f)
            {
                _burst.enabled = false;
            }
        }

        private void TickRing(float deltaTime)
        {
            if (_ringTimer <= 0f)
            {
                return;
            }
            _ringTimer -= deltaTime;
            var progress = 1f - Mathf.Clamp01(_ringTimer / RingSeconds);
            var eased = 1f - (1f - progress) * (1f - progress);
            var diameter = Mathf.Lerp(1f, PurgeRadius * 2f, eased);
            _ring.transform.localScale = new Vector3(diameter, diameter, 1f);
            var color = Theme.RingColor;
            color.a *= 1f - progress;
            _ring.color = color;
            if (_ringTimer <= 0f)
            {
                _ring.enabled = false;
            }
        }

        private void PushEnemies(Vector2 center, float radius, float speed)
        {
            var found = _hash.Query(center, radius, _queryBuffer);
            for (var i = 0; i < found; i++)
            {
                var index = _queryBuffer[i];
                if (index >= _enemies.Count)
                {
                    continue;
                }
                var enemy = _enemies[index];
                if (enemy.IsDead)
                {
                    continue;
                }
                var away = enemy.Position - center;
                var distance = away.magnitude;
                var direction = distance > 0.0001f ? away / distance : Vector2.up;
                enemy.Knock(direction, speed * (1f - 0.5f * Mathf.Clamp01(distance / radius)));
            }
        }

        private void PlayPickup()
        {
            var now = Time.unscaledTime;
            if (now - _lastPickupSound < PickupSoundGap)
            {
                return;
            }
            _lastPickupSound = now;
            _sfx.Play(_pickupClip, 0.3f, _pickupLadder.Next(now));
        }

        private void SyncPause()
        {
            TimeControl.Arbiter.SetPaused(this, IsPaused);
        }

        private void ShowBanner(string text)
        {
            _banner = text;
            _bannerTimer = BannerSeconds;
        }

        private void PlayToll()
        {
            var now = Time.unscaledTime;
            if (now - _lastToll < TollGap)
            {
                return;
            }
            _lastToll = now;
            _sfx.Play(_tollClip, 0.35f);
        }

        private bool HasMouthsLeft()
        {
            return _hordeSize > 0 || _mouthsSpawned < _regionMouths;
        }

        private int OpenMouths()
        {
            var open = 0;
            for (var i = 0; i < _nodes.Count; i++)
            {
                if (!_nodes[i].IsDead)
                {
                    open++;
                }
            }
            return open;
        }

        private bool InsideAtalaiaLight(Vector2 position, float margin)
        {
            if (_atalaia == null || !_atalaia.IsLit)
            {
                return false;
            }
            var reach = _atalaia.CleanRadius + margin;
            return (position - _atalaia.Position).sqrMagnitude <= reach * reach;
        }

        private void TickDay(float deltaTime)
        {
            if (_day.Tick(deltaTime) > 0)
            {
                OnHourChanged();
            }
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= deltaTime;
            }
            if (_atalaia.Tick(deltaTime, _leaderPosition, !_commanderDown))
            {
                OnAtalaiaRelit();
            }
            if (_atalaia.IsLit)
            {
                _healTimer -= deltaTime;
                if (_healTimer <= 0f)
                {
                    _healTimer = AtalaiaHealInterval;
                    HealAlliesInRadius(_atalaia.Position, _atalaia.CleanRadius, _atalaiaHeal);
                    if (InsideAtalaiaLight(_carroccioPosition, 0f))
                    {
                        _carroccio.Mend(_atalaiaHeal);
                    }
                }
            }
            if (_won || _hordeSize > 0 || !_atalaia.IsLit || _hour < Terca || HasMouthsLeft() || OpenMouths() > 0)
            {
                return;
            }
            WinRegion();
        }

        private void OnHourChanged()
        {
            var hour = Mathf.Min(_day.Index, Vesperas);
            if (_hordeSize > 0)
            {
                hour = Mathf.Min(hour, Noa);
            }
            if (hour == _hour)
            {
                return;
            }
            _hour = hour;
            Mark("hour", hour);
            ShowBanner(Theme.HourBanners[hour]);
            _sfx.Play(_bellClip, 0.8f);
            if (hour == Terca)
            {
                _nodeTimer = 0f;
            }
            if (hour == Vesperas && !_won)
            {
                EndDay();
            }
        }

        private void OnAtalaiaRelit()
        {
            Mark("relit");
            var center = _atalaia.Position;
            var radiusSqr = _atalaia.CleanRadius * _atalaia.CleanRadius;
            for (var i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (!node.IsDead && (node.Position - center).sqrMagnitude <= radiusSqr)
                {
                    node.Purge();
                }
            }
            PushEnemies(center, _atalaia.CleanRadius, PurgeKnock);
            _ring.transform.position = center;
            _ring.enabled = true;
            _ringTimer = RingSeconds;
            _shake.Add(0.5f);
            TimeControl.Hitstop(0.08f);
            _sfx.Play(_pealClip, 0.9f);
            ShowBanner(Theme.RelitText);
        }

        private void WinRegion()
        {
            _won = true;
            Mark("won");
            _waveTimer = WaveSeconds;
            _wave.transform.position = _atalaia.Position;
            _wave.enabled = true;
            _sfx.Play(_pealClip, 1f);
            _sfx.Play(_levelClip, 0.6f);
            _shake.Add(0.6f);
            ShowBanner(Theme.RegionClean);
        }

        private void TickWave(float deltaTime)
        {
            if (_waveTimer > 0f)
            {
                _waveTimer -= deltaTime;
                var progress = 1f - Mathf.Clamp01(_waveTimer / WaveSeconds);
                var radius = Mathf.Lerp(1f, WaveRadius, 1f - (1f - progress) * (1f - progress));
                _wave.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
                var color = Theme.RingColor;
                color.a *= 1f - 0.7f * progress;
                _wave.color = color;
                _camera.backgroundColor = Color.Lerp(Theme.GroundColor, Theme.GrassColor, progress);
                SweepWave(radius);
                if (_waveTimer <= 0f)
                {
                    _wave.enabled = false;
                    _endTimer = EndDelaySeconds;
                }
                return;
            }
            _endTimer -= deltaTime;
            if (_endTimer <= 0f)
            {
                EndDay();
            }
        }

        private void SweepWave(float radius)
        {
            var center = _atalaia.Position;
            var radiusSqr = radius * radius;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead || (enemy.Position - center).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                if (enemy.IsTaken)
                {
                    Deliver(enemy);
                }
                else
                {
                    enemy.Purge();
                }
            }
        }

        private void EndDay()
        {
            if (_dayOver)
            {
                return;
            }
            _dayOver = true;
            Mark("day_over", _won ? 1f : 0f);
            _endText = string.Format(_won ? Theme.WonFormat : Theme.LostFormat, _kills, _purged, _fallen, _delivered, FieldBodies, RestingBodies);
            _sfx.Play(_bellClip, 0.9f, 0.8f);
            _hudRefreshAt = 0f;
            SyncPause();
        }

        private void TickDeliverance()
        {
            for (var i = _takenEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = _takenEnemies[i];
                if (enemy.IsDead || !enemy.IsTaken || enemy.Generation != _takenGenerations[i])
                {
                    RemoveTakenAt(i);
                    continue;
                }
                if (enemy.VerdictDue)
                {
                    if (_deliverChance >= 1f || Random.value < _deliverChance)
                    {
                        Deliver(enemy);
                        RemoveTakenAt(i);
                    }
                    else
                    {
                        RefuseDeliverance(enemy);
                    }
                    continue;
                }
                if (enemy.CanStartDelivery && _atalaia.Contains(enemy.Position))
                {
                    enemy.Hold(DeliverSeconds);
                    _sfx.Play(_tollClip, 0.3f, 1.6f);
                    Mark("deliverance", (int)enemy.TakenKind);
                }
            }
        }

        private void RemoveTakenAt(int index)
        {
            var last = _takenEnemies.Count - 1;
            _takenEnemies[index] = _takenEnemies[last];
            _takenGenerations[index] = _takenGenerations[last];
            _takenEnemies.RemoveAt(last);
            _takenGenerations.RemoveAt(last);
        }

        private void Deliver(Enemy enemy)
        {
            var kind = enemy.TakenKind;
            var position = enemy.Position;
            enemy.Vanish();
            SpawnRecruit(kind, position).Wound(WoundedFraction);
            _delivered++;
            _sparks.Burst(position, 0, 10);
            _sfx.Play(_pealClip, 0.6f, 1.15f);
            TimeControl.Hitstop(0.06f);
            ShowBanner(string.Format(Theme.DeliveredFormat, Theme.RecruitName(kind)));
            Mark("delivered", (int)kind);
        }

        private void RefuseDeliverance(Enemy enemy)
        {
            enemy.Refuse(DeliverRetrySeconds);
            _sfx.Play(_hurtClip, 0.5f, 0.6f);
            ShowBanner(Theme.DeliveryFailed);
            Mark("delivery_failed", (int)enemy.TakenKind);
        }

        private void UpdateMarkers()
        {
            if (_atalaia == null || _marker == null || _carroccio == null)
            {
                return;
            }
            var show = !_dayOver && !_gameOver;
            PlaceMarker(_marker, _atalaia.Position, show, _atalaia.IsLit ? Theme.FlameLitColor : Theme.MarkerColor);
            PlaceMarker(_cartMarker, _carroccio.transform.position, show && !_carroccio.IsDead, Theme.BannerColor);
            var used = 0;
            for (var i = 0; i < _nodes.Count && used < _mouthMarkers.Length; i++)
            {
                var node = _nodes[i];
                if (!node.IsDead && PlaceMarker(_mouthMarkers[used], node.Position, show, Theme.NodeColor))
                {
                    used++;
                }
            }
            for (var i = used; i < _mouthMarkers.Length; i++)
            {
                _mouthMarkers[i].enabled = false;
            }
        }

        private bool PlaceMarker(SpriteRenderer marker, Vector2 target, bool show, Color color)
        {
            var halfExtents = new Vector2(_camera.orthographicSize * _camera.aspect - MarkerMargin, _camera.orthographicSize - MarkerMargin);
            var pinned = ScreenEdge.TryPin(_cameraFollow, halfExtents, target, out var position, out var degrees);
            marker.enabled = show && pinned;
            if (!marker.enabled)
            {
                return false;
            }
            marker.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, degrees));
            marker.color = color;
            return true;
        }

        private SpriteRenderer CreateMarker(string markerName, Color color)
        {
            var marker = CreateSprite(_world, markerName, Shapes.Arrow, color, 20);
            marker.transform.localScale = new Vector3(MarkerScale, MarkerScale, 1f);
            marker.enabled = false;
            return marker;
        }

        private static void DressCommander(Transform commander)
        {
            var outline = CreateSprite(commander, "Contorno", Shapes.Circle, Theme.OutlineColor, 9);
            outline.transform.localScale = new Vector3(CommanderOutlineScale, CommanderOutlineScale, 1f);
            var upright = CreateSprite(commander, "Cruz", Shapes.Square, Theme.CrossColor, 11);
            upright.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            upright.transform.localScale = new Vector3(0.15f, 0.66f, 1f);
            var arms = CreateSprite(commander, "Cruz", Shapes.Square, Theme.CrossColor, 11);
            arms.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            arms.transform.localScale = new Vector3(0.46f, 0.15f, 1f);
        }

        private static void DressCarroccio(Transform cart)
        {
            Dress(cart, "Roda", Shapes.Circle, Theme.OutlineColor, CarroccioOrder - 1, -0.42f, -0.5f, 0.34f, 0.34f);
            Dress(cart, "Roda", Shapes.Circle, Theme.OutlineColor, CarroccioOrder - 1, 0.42f, -0.5f, 0.34f, 0.34f);
            Dress(cart, "Mastro", Shapes.Square, Theme.MastColor, CarroccioOrder + 1, 0f, 0.55f, 0.07f, 0.9f);
            Dress(cart, "Estandarte", Shapes.Square, Theme.BannerColor, CarroccioOrder + 2, 0.21f, 0.82f, 0.36f, 0.26f);
            Dress(cart, "Cruz", Shapes.Square, Theme.CrossColor, CarroccioOrder + 3, 0.21f, 0.81f, 0.05f, 0.2f);
            Dress(cart, "Cruz", Shapes.Square, Theme.CrossColor, CarroccioOrder + 3, 0.21f, 0.85f, 0.16f, 0.05f);
            Dress(cart, "Sino", Shapes.Circle, Theme.BellColor, CarroccioOrder + 1, -0.2f, 0.05f, 0.3f, 0.3f);
        }

        private static void Dress(Transform parent, string partName, Sprite sprite, Color color, int order, float x, float y, float width, float height)
        {
            var part = CreateSprite(parent, partName, sprite, color, order);
            part.transform.localPosition = new Vector3(x, y, 0f);
            part.transform.localScale = new Vector3(width, height, 1f);
        }

        private void LeaveBody(Vector2 position, RecruitKind kind)
        {
            _bodies.Add(position);
            var body = CreateSprite(_world, Theme.BodyName, Shapes.Square, Theme.BodyColor(kind), -2);
            body.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Random.Range(0f, 180f)));
            body.transform.localScale = new Vector3(0.62f, 0.24f, 1f);
            Mark("body", (int)kind);
        }

        private int CountBodies(bool inLight)
        {
            var count = 0;
            for (var i = 0; i < _bodies.Count; i++)
            {
                if (InsideAtalaiaLight(_bodies[i], 0f) == inLight)
                {
                    count++;
                }
            }
            return count;
        }

        private Atalaia CreateAtalaia(Vector2 position)
        {
            var atalaia = CreateBody<Atalaia>(Theme.AtalaiaName, Shapes.FramedSquare, Theme.StoneColor, position, 1.6f, 4);
            var flame = CreateSprite(atalaia.transform, "Chama", Shapes.Circle, Theme.FlameDarkColor, 11);
            flame.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            flame.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            var range = CreateSprite(_world, "Alcance", Shapes.Ring, Theme.RangeColor, -3);
            range.transform.position = position;
            range.transform.localScale = new Vector3(_relightRange * 2f, _relightRange * 2f, 1f);
            var lightCircle = CreateSprite(_world, "Luz", Shapes.Circle, Theme.LightColor, -4);
            lightCircle.transform.position = position;
            lightCircle.transform.localScale = new Vector3(_cleanRadius * 2f, _cleanRadius * 2f, 1f);
            atalaia.Init(flame, range, lightCircle, _relightRange, _relightSeconds, _cleanRadius);
            return atalaia;
        }

        private SpriteRenderer[] CreateSparks()
        {
            var root = new GameObject("Sparks").transform;
            root.SetParent(_world, false);
            var renderers = new SpriteRenderer[SparkCapacity];
            for (var i = 0; i < renderers.Length; i++)
            {
                renderers[i] = CreateSprite(root, "Spark", Shapes.Circle, Theme.SparkColor, 9);
                renderers[i].transform.localScale = new Vector3(SparkScale, SparkScale, 1f);
            }
            return renderers;
        }

        private void BuildSounds()
        {
            _sfx = SfxPlayer.Create(transform, SfxVoices);
            _sfx.Volume = 0.55f;
            if (_pealClip != null)
            {
                return;
            }
            _hitClip = SfxSynth.ToClip("Hit", SfxSynth.Mix(SfxSynth.Noise(0.06f, 55f, 0.55f, 11), 0.6f, SfxSynth.Tone(220f, 120f, 0.06f, 50f), 0.4f));
            _pickupClip = SfxSynth.ToClip("Pickup", SfxSynth.Tone(880f, 1175f, 0.08f, 38f));
            _fireClip = SfxSynth.ToClip("Fire", SfxSynth.Mix(SfxSynth.Noise(0.45f, 7f, 0.85f, 23), 0.6f, SfxSynth.Tone(160f, 60f, 0.45f, 6f), 0.4f));
            _boomClip = SfxSynth.ToClip("Boom", SfxSynth.Mix(SfxSynth.Tone(90f, 38f, 0.7f, 5f), 0.7f, SfxSynth.Noise(0.7f, 6f, 0.92f, 37), 0.3f));
            _hurtClip = SfxSynth.ToClip("Hurt", SfxSynth.Mix(SfxSynth.Tone(300f, 140f, 0.14f, 18f), 0.6f, SfxSynth.Noise(0.14f, 20f, 0.6f, 51), 0.4f));
            _levelClip = SfxSynth.ToClip("Level", SfxSynth.Mix(SfxSynth.Tone(523f, 523f, 0.6f, 4f), 0.5f, SfxSynth.Tone(784f, 784f, 0.6f, 4f), 0.5f));
            _bellClip = SfxSynth.ToClip("Bell", SfxSynth.Partials(196f, BellRatios, BellGains, 3f, 0.9f));
            _tollClip = SfxSynth.ToClip("Toll", SfxSynth.Partials(147f, BellRatios, BellGains, 2.2f, 1.4f));
            var strike = SfxSynth.Normalize(SfxSynth.Partials(392f, BellRatios, BellGains, 1.1f, 2.4f), 0.38f);
            var peal = SfxSynth.Overlay(SfxSynth.Overlay(strike, strike, 0.14f, 0.85f), strike, 0.28f, 0.7f);
            _pealClip = SfxSynth.ToClip("Peal", SfxSynth.Normalize(peal, 0.9f));
        }

        private void ReadCards(Keyboard keyboard, Gamepad gamepad)
        {
            var waited = Time.unscaledTime - _cardsOpenedAt;
            if (_autopilot)
            {
                if (_hordeSize > 0 || waited >= AutopilotPickSeconds)
                {
                    ChooseCard(_level % CardCount);
                }
                return;
            }
            var mouse = Mouse.current;
            if (mouse != null && _cardHover >= 0 && mouse.delta.ReadValue().sqrMagnitude > 0.01f)
            {
                _cardFocus = _cardHover;
            }
            if (waited < CardInputDelay)
            {
                return;
            }
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                {
                    ChooseCard(0);
                    return;
                }
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                {
                    ChooseCard(1);
                    return;
                }
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                {
                    ChooseCard(2);
                    return;
                }
                if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
                {
                    MoveCardFocus(-1);
                }
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
                {
                    MoveCardFocus(1);
                }
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                {
                    ChooseCard(_cardFocus);
                    return;
                }
            }
            if (gamepad == null)
            {
                return;
            }
            if (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftStick.left.wasPressedThisFrame)
            {
                MoveCardFocus(-1);
            }
            if (gamepad.dpad.right.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame)
            {
                MoveCardFocus(1);
            }
            if (gamepad.buttonSouth.wasPressedThisFrame)
            {
                ChooseCard(_cardFocus);
            }
        }

        private void MoveCardFocus(int step)
        {
            _cardFocus = Mathf.Clamp(_cardFocus + step, 0, CardCount - 1);
        }

        private static bool NightPressed(Keyboard keyboard, Gamepad gamepad)
        {
            return (keyboard != null && keyboard.nKey.wasPressedThisFrame) || (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame);
        }

        private static bool RestartPressed(Keyboard keyboard, Gamepad gamepad)
        {
            return (keyboard != null && keyboard.rKey.wasPressedThisFrame) || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
        }

        private void OpenCards()
        {
            _cardsOpenedAt = Time.unscaledTime;
            _cardFocus = 1;
            _cardHover = -1;
            _cardHeader = string.Format(Theme.LevelUpFormat, _level);
            var skip = Random.Range(0, KindCount);
            var card = 0;
            for (var i = 0; i < KindCount && card < CardCount; i++)
            {
                if (i == skip)
                {
                    continue;
                }
                var kind = (RecruitKind)i;
                _cardKinds[card] = kind;
                _cardTitles[card] = Theme.RecruitName(kind);
                _cardBodies[card] = Theme.CardBody(kind, _armyCounts[i]);
                card++;
            }
        }

        public void AdvanceHour()
        {
            if (_day == null || _day.IsFinished || _dayOver)
            {
                return;
            }
            if (_day.Tick(_day.RemainingInPhase + 0.001f) > 0)
            {
                OnHourChanged();
            }
        }

        public void ChooseRecruit(RecruitKind kind)
        {
            if (_pendingLevelUps <= 0)
            {
                return;
            }
            Mark("recruit", (int)kind);
            SpawnRecruit(kind, _leader.transform.position);
            _pendingLevelUps--;
            _menuFrame = Time.frameCount;
            if (_pendingLevelUps > 0)
            {
                OpenCards();
            }
            SyncPause();
        }

        public void ChooseCard(int index)
        {
            ChooseRecruit(_cardKinds[Mathf.Clamp(index, 0, CardCount - 1)]);
        }

        private void EruptNode()
        {
            if (_nodes.Count >= _maxNodes || !HasMouthsLeft())
            {
                return;
            }
            Vector2 center = _leader.transform.position;
            var outerRing = _cleanRadius + _nodeMaxRadius;
            for (var attempt = 0; attempt < EruptAttempts; attempt++)
            {
                var position = attempt < EruptAttempts / 2
                    ? center + RandomDirection() * Random.Range(8f, 11f)
                    : _atalaia.Position + RandomDirection() * Random.Range(outerRing, outerRing + 5f);
                if (InsideAtalaiaLight(position, _nodeMaxRadius * 0.5f))
                {
                    continue;
                }
                SpawnNode(position, null);
                return;
            }
        }

        private void SpawnWave()
        {
            var health = CurrentEnemyHealth();
            var count = 1 + Mathf.FloorToInt(_elapsed / 60f);
            Vector2 center = _leader.transform.position;
            for (var i = 0; i < count; i++)
            {
                SpawnEnemy(center + RandomDirection() * _spawnRadius, Theme.EnemyColor, health, false);
            }
        }

        private float CurrentEnemyHealth()
        {
            return _enemyHealth + _enemyHealthPerMinute * (_elapsed / 60f);
        }

        private Enemy SpawnEnemy(Vector2 position, Color color, float health, bool brute, int takenKind = -1)
        {
            Enemy enemy;
            if (_enemyPool.Count > 0)
            {
                enemy = _enemyPool.Pop();
                enemy.gameObject.SetActive(true);
            }
            else
            {
                enemy = CreateBody<Enemy>(Theme.EnemyName, Shapes.FramedSquare, color, position, 1f, 4);
                Mark("enemy_new", _enemies.Count);
            }
            if (brute)
            {
                enemy.Spawn(this, position, color, BruteScale, health * 4f, _enemySpeed * 0.7f, _enemyContactDamage * 3f);
            }
            else
            {
                enemy.Spawn(this, position, color, EnemyScale, health, _enemySpeed, _enemyContactDamage, takenKind);
            }
            enemy.SetLit(_light.Contains(position, 0f), _emberSprite);
            _enemies.Add(enemy);
            return enemy;
        }

        private Recruit SpawnRecruit(RecruitKind kind, Vector2 position)
        {
            var recruit = CreateBody<Recruit>(Theme.RecruitName(kind), Shapes.Circle, Theme.RecruitColor(kind), position, RecruitScale, 5);
            recruit.Init(this, kind, _recruits.Count);
            _recruits.Add(recruit);
            if (_recruits.Count > _recruitPositions.Length)
            {
                System.Array.Resize(ref _recruitPositions, _recruitPositions.Length * 2);
            }
            _armyCounts[(int)kind]++;
            if (kind == RecruitKind.Lantern)
            {
                var lamp = CreateSprite(recruit.transform, Theme.LanternName, Shapes.Circle, Theme.LanternColor, 6);
                lamp.transform.localPosition = LampOffset;
                lamp.transform.localScale = new Vector3(LampScale, LampScale, 1f);
                UpdateArmyLight();
                return recruit;
            }
            if (kind != RecruitKind.Aura)
            {
                return recruit;
            }
            var aura = CreateSprite(recruit.transform, "Aura", Shapes.Ring, Theme.AuraColor, 1);
            var diameter = recruit.Range * 2f / RecruitScale;
            aura.transform.localScale = new Vector3(diameter, diameter, 1f);
            return recruit;
        }

        private void UpdateArmyLight()
        {
            _armyLightRadius = _lightBase + _lightPerLantern * _armyCounts[(int)RecruitKind.Lantern];
            if (_armyLight == null)
            {
                return;
            }
            var diameter = _armyLightRadius * 2f / CarroccioScale;
            _armyLight.transform.localScale = new Vector3(diameter, diameter, 1f);
        }

        private void ScatterDecor()
        {
            for (var i = 0; i < 300; i++)
            {
                var position = new Vector2(Random.Range(-60f, 60f), Random.Range(-60f, 60f));
                CreateBody<Transform>("Shrub", Shapes.Circle, Theme.DecorColor, position, Random.Range(0.3f, 1.2f), -10);
            }
        }

        private void Sweep()
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                if (!enemy.IsDead)
                {
                    continue;
                }
                enemy.gameObject.SetActive(false);
                _enemyPool.Push(enemy);
                var last = _enemies.Count - 1;
                _enemies[i] = _enemies[last];
                _enemies.RemoveAt(last);
            }
            for (var i = _nodes.Count - 1; i >= 0; i--)
            {
                var node = _nodes[i];
                if (!node.IsDead)
                {
                    continue;
                }
                Destroy(node.gameObject);
                _nodes.RemoveAt(i);
            }
            var removed = false;
            for (var i = _recruits.Count - 1; i >= 0; i--)
            {
                var recruit = _recruits[i];
                if (!recruit.IsDead)
                {
                    continue;
                }
                Destroy(recruit.gameObject);
                _recruits.RemoveAt(i);
                removed = true;
            }
            if (!removed)
            {
                return;
            }
            for (var i = 0; i < _recruits.Count; i++)
            {
                _recruits[i].SetSlot(i);
            }
        }

        private T CreateBody<T>(string bodyName, Sprite sprite, Color color, Vector2 position, float scale, int order) where T : Component
        {
            var body = new GameObject(bodyName);
            body.transform.SetParent(_world, false);
            body.transform.position = position;
            body.transform.localScale = new Vector3(scale, scale, 1f);
            Paint(body.AddComponent<SpriteRenderer>(), sprite, color, order);
            if (typeof(T) == typeof(Transform))
            {
                return body.transform as T;
            }
            return body.AddComponent<T>();
        }

        private static SpriteRenderer CreateSprite(Transform parent, string spriteName, Sprite sprite, Color color, int order)
        {
            var child = new GameObject(spriteName);
            child.transform.SetParent(parent, false);
            var spriteRenderer = child.AddComponent<SpriteRenderer>();
            Paint(spriteRenderer, sprite, color, order);
            return spriteRenderer;
        }

        private static void Paint(SpriteRenderer spriteRenderer, Sprite sprite, Color color, int order)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = Shapes.SpriteMaterial;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;
        }

        private static Vector2 RandomDirection()
        {
            var angle = Random.Range(0f, Mathf.PI * 2f);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static float SqrDistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            var segment = end - start;
            var lengthSqr = segment.sqrMagnitude;
            if (lengthSqr < 0.0001f)
            {
                return (point - start).sqrMagnitude;
            }
            var along = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSqr);
            return (point - (start + segment * along)).sqrMagnitude;
        }
    }
}
