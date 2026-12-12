using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype
{
    [DefaultExecutionOrder(-100)]
    public class NightController : MonoBehaviour
    {
        public const string ObjectName = "Night";
        private const string DayObjectName = "Game";
        private const string DayWorldName = "World";
        private const string WorldName = "NightWorld";
        private const int EnemyCapacity = 64;
        private const int NumberCapacity = 48;
        private const int SfxVoices = 12;
        private const float CameraSize = 6.5f;
        private const float HudRefreshSeconds = 0.1f;
        private const float BannerSeconds = 3f;
        private const float SeparationSpacing = 0.85f;
        private const float WolfSpacing = 1f;
        private const float SeparationPush = 5f;
        private const float WolfScale = 1.25f;
        private const float EnemyScale = 0.8f;
        private const float MouthScale = 1.1f;
        private const float SlashSeconds = 0.1f;
        private const float AutopilotReach = 1.2f;
        private const float AutopilotDashRange = 5f;
        private const float AutopilotLaunchEvery = 2.5f;
        private const int AutopilotHowlCrowd = 2;
        private const float HowlRingSeconds = 0.3f;
        private const float BlowInnerRadius = 0.3f;
        private const int DecorCount = 70;
        private const float DecorRadius = 32f;
        private const int OpeningPerMouth = 2;
        private const float MarkerMargin = 0.9f;
        private const float MarkerScale = 0.6f;
        private const float RaspGap = 0.06f;
        private const float MouthSwell = 0.35f;
        private const float PackSpread = 1.2f;
        private const float BurstRingSeconds = 0.3f;
        private const float SampleSeconds = 10f;
        private const float SlowSectionMs = 4f;
        private const float AutopilotBurstMargin = 0.5f;
        private const float AutopilotHomeRadius = 4f;
        private const int AutopilotDodgeCrowd = 2;
        private static readonly Vector2 CampPosition = new Vector2(0f, -15f);
        private static readonly float[] BellRatios = { 0.5f, 1f, 2f, 2.4f, 3f, 4f };
        private static readonly float[] BellGains = { 0.45f, 1f, 0.7f, 0.5f, 0.35f, 0.25f };

        [Header("Wolf")]
        [SerializeField] private float _wolfSpeed = 7f;
        [SerializeField] private float _wolfMaxHealth = 60f;
        [SerializeField] private float[] _chainDamage = { 5f, 5f, 9f };
        [SerializeField] private float _blowSeconds = 0.25f;
        [SerializeField] private float _blowLandsAt = 0.07f;
        [SerializeField] private float _blowReach = 1.5f;
        [SerializeField] private float _blowArcDegrees = 130f;
        [SerializeField] private float _hitstunSeconds = 0.3f;
        [SerializeField] private float _staggerSeconds = 0.7f;
        [SerializeField] private float _blowPush = 2.5f;
        [SerializeField] private float _finisherPush = 9f;
        [SerializeField] private float _blowHitstop = 0.04f;
        [SerializeField] private float _finisherHitstop = 0.07f;
        [SerializeField] private float _dashDistance = 3f;
        [SerializeField] private float _dashSeconds = 0.15f;
        [SerializeField] private int _dashCharges = 2;
        [SerializeField] private float _dashRefillSeconds = 1.2f;
        [SerializeField] private float _comboWindow = 1.2f;
        [SerializeField] private float _launchDamage = 4f;
        [SerializeField] private float _launchSeconds = 0.35f;
        [SerializeField] private float _launchLandsAt = 0.1f;
        [SerializeField] private float _launchAirSeconds = 0.8f;
        [SerializeField] private float _launchPeak = 1.2f;
        [SerializeField] private float _juggleHoldSeconds = 0.3f;
        [SerializeField] private float _juggleStep = 0.1f;
        [SerializeField] private int _maxJuggleHits = 9;
        [SerializeField] private float _airPushScale = 0.25f;
        [SerializeField] private float _landingStunSeconds = 0.25f;
        [SerializeField] private float _howlRadius = 4f;
        [SerializeField] private float _howlAirSeconds = 1f;
        [SerializeField] private float _howlRefillSeconds = 20f;
        [SerializeField] private float _howlSeconds = 0.4f;
        [SerializeField] private float _howlLandsAt = 0.1f;

        [Header("Horde")]
        [SerializeField] private float _enemyHealth = 14f;
        [SerializeField] private float _enemySpeed = 2.6f;
        [SerializeField] private float _enemyStrikeRange = 1.1f;
        [SerializeField] private float _enemyStrikeReach = 1.35f;
        [SerializeField] private float _enemyWindupSeconds = 0.45f;
        [SerializeField] private float _enemyStrikeCooldown = 0.9f;
        [SerializeField] private float _enemyDamage = 6f;
        [SerializeField] private int _maxAlive = 24;
        [SerializeField] private int _packSize = 5;
        [SerializeField] private float _firstPackSeconds = 6f;
        [SerializeField] private float _packIntervalStart = 10f;
        [SerializeField] private float _packIntervalMin = 6f;
        [SerializeField] private float _mouthWindupSeconds = 0.45f;
        [SerializeField] private float _burstRadius = 2f;
        [SerializeField] private float _burstDamage = 10f;
        [SerializeField] private float _burstThrow = 3f;
        [SerializeField] private float _throwSeconds = 0.25f;
        [SerializeField] private Vector2[] _mouths = { new Vector2(9f, 6f), new Vector2(-10f, -3f) };

        [Header("Night")]
        [SerializeField] private float _nightSeconds = 240f;
        [SerializeField] private bool _autopilot;

        private readonly List<NightEnemy> _enemies = new List<NightEnemy>(EnemyCapacity);
        private readonly Stack<NightEnemy> _pool = new Stack<NightEnemy>(EnemyCapacity);
        private readonly Vector2[] _positions = new Vector2[EnemyCapacity];
        private readonly TraumaShake _shake = new TraumaShake(7f);
        private readonly PitchLadder _hitLadder = new PitchLadder(0.6f, 12);
        private readonly Hud _hud = new Hud(Theme.BoneColor);
        private readonly string[] _hudText = new string[2];
        private readonly SectionTimer _updateTimer = new SectionTimer();
        private readonly SectionTimer _lateTimer = new SectionTimer();
        private readonly SectionTimer _guiTimer = new SectionTimer();
        private FloatingNumbers _numbers;
        private ComboCounter _combo;
        private Camera _camera;
        private Transform _world;
        private Wolf _wolf;
        private SpriteRenderer _slash;
        private SpriteRenderer _howlRing;
        private SpriteRenderer _campMarker;
        private SpriteRenderer[] _mouthSprites;
        private SpriteRenderer[] _burstRings;
        private SfxPlayer _sfx;
        private RunLog _events;
        private string _eventsPath;
        private static AudioClip _hitClip;
        private static AudioClip _finisherClip;
        private static AudioClip _swingClip;
        private static AudioClip _dashClip;
        private static AudioClip _hurtClip;
        private static AudioClip _killClip;
        private static AudioClip _howlClip;
        private static AudioClip _raspClip;
        private static AudioClip _groanClip;
        private static AudioClip _burstClip;
        private static AudioClip _bellClip;
        private Vector3 _cameraFollow;
        private string _banner;
        private string _endText;
        private float _bannerTimer;
        private float _slashTimer;
        private float _howlRingTimer;
        private float _hudRefreshAt;
        private float _clock;
        private float _packTimer;
        private float _mouthWindup;
        private float _burstRingTimer;
        private float _nextSampleAt = SampleSeconds;
        private float _damageTaken;
        private int _kills;
        private int _lastAirHits;
        private float _autoLaunchAt;
        private float _lastRaspAt = float.NegativeInfinity;
        private int _fieldDead;
        private bool _spitting = true;
        private bool _over;

        public Wolf Wolf => _wolf;
        public bool IsOver => _over;
        public bool Autopilot => _autopilot;
        public int Kills => _kills;
        public int EnemyCount => _enemies.Count;
        public int BestChain => _combo.Best;
        public int ComboCount => _combo.Count(Time.time);
        public float DamageTaken => _damageTaken;
        public string EndText => _endText;
        public int FieldDead => _fieldDead;
        public bool CampMarkerShown => _campMarker != null && _campMarker.enabled;
        public Vector2 CampLight => CampPosition;
        public bool MouthsWindingUp => _mouthWindup > 0f;
        public float MouthWindupLeft => _mouthWindup;
        public float MouthWindupSeconds => _mouthWindupSeconds;
        public int MouthCount => _mouths.Length;
        public int PackSize => _packSize;
        public int MaxAlive => _maxAlive;
        public float BurstRadius => _burstRadius;
        public float BurstDamage => _burstDamage;
        public float BurstThrow => _burstThrow;
        public float ThrowSeconds => _throwSeconds;
        public float WolfSpeed => _wolfSpeed;
        public float BlowSeconds => _blowSeconds;
        public float BlowLandsAt => _blowLandsAt;
        public int ChainLength => _chainDamage.Length;
        public float DashDistance => _dashDistance;
        public float DashSeconds => _dashSeconds;
        public float DashRefillSeconds => _dashRefillSeconds;
        public float EnemySpeed => _enemySpeed;
        public float EnemyStrikeRange => _enemyStrikeRange;
        public float EnemyStrikeReach => _enemyStrikeReach;
        public float EnemyWindupSeconds => _enemyWindupSeconds;
        public float EnemyStrikeCooldown => _enemyStrikeCooldown;
        public float EnemyDamage => _enemyDamage;
        public float LaunchSeconds => _launchSeconds;
        public float LaunchLandsAt => _launchLandsAt;
        public float LaunchAirSeconds => _launchAirSeconds;
        public float LaunchGravity => 8f * _launchPeak / (_launchAirSeconds * _launchAirSeconds);
        public float LaunchLift => LaunchGravity * _launchAirSeconds * 0.5f;
        public float JuggleLift => LaunchGravity * _juggleHoldSeconds * 0.5f;
        public float AirPushScale => _airPushScale;
        public float LandingStunSeconds => _landingStunSeconds;
        public int LastAirHits => _lastAirHits;
        public float HowlRadius => _howlRadius;
        public float HowlAirSeconds => _howlAirSeconds;
        public float HowlRefillSeconds => _howlRefillSeconds;
        public float HowlSeconds => _howlSeconds;
        public float HowlLandsAt => _howlLandsAt;
        public float HowlLift => LaunchGravity * _howlAirSeconds * 0.5f;

        public static NightController Begin()
        {
            return Begin(0);
        }

        public static NightController Begin(int fieldDead)
        {
            Retire(GameObject.Find(ObjectName));
            return Begin(GameObject.Find(DayObjectName), GameObject.Find(DayWorldName), fieldDead);
        }

        public static NightController Begin(GameObject day, GameObject dayWorld, int fieldDead)
        {
            Retire(day);
            Retire(dayWorld);
            var night = new GameObject(ObjectName).AddComponent<NightController>();
            night._fieldDead = Mathf.Max(0, fieldDead);
            return night;
        }

        public static void ReturnToDay()
        {
            Retire(GameObject.Find(ObjectName));
            if (GameObject.Find(DayObjectName) == null)
            {
                new GameObject(DayObjectName).AddComponent<GameController>();
            }
        }

        private static void Retire(GameObject found)
        {
            if (found == null)
            {
                return;
            }
            found.SetActive(false);
            Destroy(found);
        }

        private void BackToDay()
        {
            Retire(gameObject);
            new GameObject(DayObjectName).AddComponent<GameController>();
        }

        private void Awake()
        {
            useGUILayout = false;
            _autopilot = _autopilot || CommandLine.Has("-autopilot");
            TimeControl.Ensure();
            _eventsPath = CommandLine.Value("-events");
            if (!string.IsNullOrEmpty(_eventsPath))
            {
                _events = new RunLog();
                _events.Begin("night");
            }
            _numbers = new FloatingNumbers(NumberCapacity);
            _combo = new ComboCounter(_comboWindow);
            _maxAlive = Mathf.Clamp(_maxAlive, 1, EnemyCapacity);
            BuildSounds();
            BuildNight();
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

        private void Mark(string eventName, float value = 0f)
        {
            if (_events != null)
            {
                _events.Mark(eventName, Time.unscaledTime, value);
            }
        }

        public NightEnemy SpawnEnemyAt(Vector2 position, float health)
        {
            if (_enemies.Count >= EnemyCapacity)
            {
                return null;
            }
            var enemy = _pool.Count > 0 ? _pool.Pop() : CreateEnemy();
            enemy.Spawn(position, health);
            _enemies.Add(enemy);
            return enemy;
        }

        public void SetSpitting(bool spitting)
        {
            _spitting = spitting;
        }

        public void SpitNow()
        {
            if (_mouthWindup <= 0f && !_over)
            {
                OpenMouths();
            }
        }

        public Vector2 MouthAt(int index)
        {
            return _mouths[index];
        }

        public Color MouthColor(int index)
        {
            return _mouthSprites[index].color;
        }

        public void ClearHorde()
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                _enemies[i].gameObject.SetActive(false);
                _pool.Push(_enemies[i]);
            }
            _enemies.Clear();
        }

        public void AdvanceToMatinas()
        {
            _clock = _nightSeconds;
            EndNight(false);
        }

        public NightEnemy NearestEnemy(Vector2 position, float radius)
        {
            NightEnemy best = null;
            var bestSqr = radius * radius;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead)
                {
                    continue;
                }
                var sqr = (enemy.Position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    best = enemy;
                    bestSqr = sqr;
                }
            }
            return best;
        }

        public float ChainDamage(int index)
        {
            return _chainDamage[Mathf.Clamp(index, 0, _chainDamage.Length - 1)];
        }

        public void ResolveBlow(int chain, Vector2 origin, Vector2 facing)
        {
            _lastAirHits = 0;
            var finisher = chain >= ChainLength - 1;
            var damage = ChainDamage(chain);
            var arc = new Arc2D(origin, facing, _blowReach, _blowArcDegrees, BlowInnerRadius);
            var push = finisher ? _finisherPush : _blowPush;
            var stun = finisher ? _staggerSeconds : _hitstunSeconds;
            var now = Time.time;
            var hits = 0;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead)
                {
                    continue;
                }
                if (!arc.Contains(enemy.Position, out var sqr))
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                var away = distance > 0.0001f ? (enemy.Position - origin) / distance : arc.Facing;
                var dealt = damage * JuggleMultiplier(enemy);
                enemy.TakeBlow(dealt, away * push, stun, finisher);
                _numbers.Add(enemy.Position, dealt);
                _combo.Hit(now);
                _lastAirHits = Mathf.Max(_lastAirHits, enemy.AirHits);
                hits++;
            }
            ShowSlash(origin, facing, finisher);
            if (hits == 0)
            {
                _sfx.Play(_swingClip, 0.45f, 1f + chain * 0.08f);
                return;
            }
            TimeControl.Hitstop(finisher ? _finisherHitstop : _blowHitstop);
            var pitch = _hitLadder.Next(Time.unscaledTime);
            _sfx.Play(finisher ? _finisherClip : _hitClip, 0.8f, pitch);
            if (finisher)
            {
                _shake.Add(0.3f);
            }
        }

        public void ResolveLaunch(Vector2 origin, Vector2 facing)
        {
            _lastAirHits = 0;
            var arc = new Arc2D(origin, facing, _blowReach, _blowArcDegrees, BlowInnerRadius);
            NightEnemy best = null;
            var bestSqr = float.MaxValue;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead || !arc.Contains(enemy.Position, out var sqr) || sqr >= bestSqr)
                {
                    continue;
                }
                best = enemy;
                bestSqr = sqr;
            }
            ShowSlash(origin, facing, true);
            if (best == null)
            {
                _sfx.Play(_swingClip, 0.45f, 0.8f);
                return;
            }
            var dealt = _launchDamage * JuggleMultiplier(best);
            best.Launch(dealt, LaunchLift);
            _numbers.Add(best.Position, dealt);
            _combo.Hit(Time.time);
            _lastAirHits = best.AirHits;
            TimeControl.Hitstop(_finisherHitstop);
            _sfx.Play(_finisherClip, 0.8f, 1.25f);
            _shake.Add(0.2f);
        }

        public int ResolveHowl(Vector2 origin)
        {
            _lastAirHits = 0;
            var radiusSqr = _howlRadius * _howlRadius;
            var now = Time.time;
            var lift = HowlLift;
            var lifted = 0;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead || (enemy.Position - origin).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                enemy.Launch(0f, lift);
                _combo.Hit(now);
                lifted++;
            }
            ShowHowl(origin);
            Mark("howl", lifted);
            _shake.Add(lifted > 0 ? 0.45f : 0.2f);
            if (lifted > 0)
            {
                TimeControl.Hitstop(_finisherHitstop);
            }
            return lifted;
        }

        public int CountWindingUpWithin(Vector2 position, float radius, out Vector2 center)
        {
            var radiusSqr = radius * radius;
            var count = 0;
            var sum = Vector2.zero;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead || !enemy.IsWindingUp || (enemy.Position - position).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                sum += enemy.Position;
                count++;
            }
            center = count > 0 ? sum / count : position;
            return count;
        }

        public int CountEnemiesWithin(Vector2 position, float radius)
        {
            var radiusSqr = radius * radius;
            var count = 0;
            for (var i = 0; i < _enemies.Count; i++)
            {
                var enemy = _enemies[i];
                if (!enemy.IsDead && (enemy.Position - position).sqrMagnitude <= radiusSqr)
                {
                    count++;
                }
            }
            return count;
        }

        public void OnWolfHowled()
        {
            _sfx.Play(_howlClip, 0.85f);
        }

        private float JuggleMultiplier(NightEnemy enemy)
        {
            return enemy.IsAirborne ? 1f + _juggleStep * Mathf.Min(enemy.AirHits + 1, _maxJuggleHits) : 1f;
        }

        public void OnEnemyStrike()
        {
            _wolf.TakeHit(_enemyDamage);
        }

        public void OnEnemyKilled()
        {
            _kills++;
            Mark("kill");
            _sfx.Play(_killClip, 0.6f, Random.Range(0.9f, 1.1f));
        }

        public void OnWolfHit(float damage)
        {
            _damageTaken += damage;
            _combo.Break();
            Mark("wolf_hit", damage);
            _shake.Add(0.35f);
            TimeControl.Hitstop(0.05f);
            _sfx.Play(_hurtClip, 0.8f);
            if (_wolf.IsDead)
            {
                EndNight(true);
            }
        }

        public void OnWolfDashed()
        {
            _sfx.Play(_dashClip, 0.5f);
        }

        public void OnEnemyWindup()
        {
            var now = Time.time;
            if (now - _lastRaspAt < RaspGap)
            {
                return;
            }
            _lastRaspAt = now;
            _sfx.Play(_raspClip, 0.3f, Random.Range(0.9f, 1.1f));
        }

        public Vector2 AutopilotMove()
        {
            Vector2 position = _wolf.transform.position;
            if (_mouthWindup > 0f && TryNearMouth(position, _burstRadius + AutopilotBurstMargin, out var fromMouth))
            {
                _wolf.Dash(fromMouth);
                return fromMouth;
            }
            if (_wolf.HowlCharges > 0 && CountEnemiesWithin(position, _howlRadius) >= AutopilotHowlCrowd)
            {
                _wolf.Howl();
                return Vector2.zero;
            }
            if (_wolf.DashCharges > 0 && CountWindingUpWithin(position, _enemyStrikeReach, out var threat) >= AutopilotDodgeCrowd)
            {
                var away = position - threat;
                away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down;
                _wolf.Dash(away);
                return away;
            }
            var target = NearestEnemy(position, DecorRadius);
            if (target == null)
            {
                var home = _mouths.Length > 0 ? _mouths[0] - position : Vector2.zero;
                return home.sqrMagnitude > AutopilotHomeRadius * AutopilotHomeRadius ? home.normalized : Vector2.zero;
            }
            var toTarget = target.Position - position;
            var distance = toTarget.magnitude;
            if (distance <= AutopilotReach)
            {
                if (!target.IsAirborne && Time.time >= _autoLaunchAt)
                {
                    _autoLaunchAt = Time.time + AutopilotLaunchEvery;
                    _wolf.Launch();
                }
                else
                {
                    _wolf.Attack();
                }
                return Vector2.zero;
            }
            if (distance > AutopilotDashRange && _wolf.DashCharges > 1)
            {
                _wolf.Dash(toTarget);
            }
            return toTarget / distance;
        }

        private void Update()
        {
            _updateTimer.Begin();
            StepNight();
            if (_updateTimer.End() > SlowSectionMs)
            {
                Mark("slow_update", _updateTimer.LastMs);
            }
        }

        private void LateUpdate()
        {
            _lateTimer.Begin();
            FollowNight();
            if (_lateTimer.End() > SlowSectionMs)
            {
                Mark("slow_late", _lateTimer.LastMs);
            }
        }

        private void OnGUI()
        {
            _guiTimer.Begin();
            DrawNight();
            if (_guiTimer.End() > SlowSectionMs)
            {
                Mark("slow_gui", _guiTimer.LastMs);
            }
        }

        private void StepNight()
        {
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if (_over)
            {
                if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || (gamepad != null && gamepad.startButton.wasPressedThisFrame))
                {
                    BackToDay();
                }
                return;
            }
            if (keyboard != null && keyboard.f4Key.wasPressedThisFrame)
            {
                AdvanceToMatinas();
                return;
            }
            var deltaTime = Time.deltaTime;
            _clock += deltaTime;
            if (_clock >= _nightSeconds)
            {
                EndNight(false);
                return;
            }
            if (_clock >= _nextSampleAt)
            {
                _nextSampleAt += SampleSeconds;
                Mark("alive", _enemies.Count);
                Mark("damage", _damageTaken);
                Mark("kills", _kills);
            }
            StepEnemies(deltaTime, _wolf.transform.position);
            _numbers.Step(deltaTime);
            StepMouths(deltaTime);
            Sweep();
        }

        private void FollowNight()
        {
            var unscaled = Time.unscaledDeltaTime;
            var target = _wolf.transform.position;
            target.z = -10f;
            _cameraFollow = Vector3.Lerp(_cameraFollow, target, 1f - Mathf.Exp(-10f * unscaled));
            _shake.Tick(unscaled);
            var now = Time.unscaledTime;
            _camera.transform.SetPositionAndRotation(_cameraFollow + (Vector3)_shake.Offset(now), Quaternion.Euler(0f, 0f, _shake.Angle(now)));
            PlaceCampMarker();
            if (_slashTimer > 0f)
            {
                _slashTimer -= unscaled;
                _slash.enabled = _slashTimer > 0f;
            }
            if (_howlRingTimer > 0f)
            {
                _howlRingTimer -= unscaled;
                DrawHowlRing();
            }
            if (_burstRingTimer > 0f)
            {
                _burstRingTimer -= unscaled;
                DrawBurstRings();
            }
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= unscaled;
            }
            RefreshHud();
        }

        private void DrawNight()
        {
            _hud.EnsureStyles();
            _hud.DrawNumbers(_numbers, _camera);
            if (!_over)
            {
                _hud.DrawHealthBar(_camera, _wolf.transform.position, _wolf.Health / _wolf.MaxHealth);
                var count = _combo.Count(Time.time);
                if (count >= 2)
                {
                    _hud.DrawCombo(count, _combo.WindowLeft(Time.time), _lastAirHits);
                }
            }
            _hud.DrawLines(_hudText);
            _hud.DrawFooter(Theme.NightControls);
            if (_bannerTimer > 0f && !_over)
            {
                _hud.DrawBanner(_banner, Mathf.Clamp01(_bannerTimer));
            }
            if (_over && _endText != null)
            {
                _hud.DrawEnd(_endText);
            }
        }

        private void RefreshHud()
        {
            var now = Time.unscaledTime;
            if (now < _hudRefreshAt)
            {
                return;
            }
            _hudRefreshAt = now + HudRefreshSeconds;
            var left = Mathf.Max(0, Mathf.CeilToInt(_nightSeconds - _clock));
            _hudText[0] = string.Format(Theme.NightHudFormat, Mathf.Max(0, Mathf.CeilToInt(_wolf.Health)), _wolf.MaxHealth, _wolf.DashCharges, _wolf.MaxDashCharges, left / 60, left % 60, _kills);
            var howlLeft = Mathf.CeilToInt(_wolf.HowlSecondsLeft);
            _hudText[1] = howlLeft > 0 ? string.Format(Theme.ChainHowlWaitFormat, _combo.Best, howlLeft) : string.Format(Theme.ChainHowlReadyFormat, _combo.Best);
        }

        private void StepEnemies(float deltaTime, Vector2 wolf)
        {
            var count = _enemies.Count;
            for (var i = 0; i < count; i++)
            {
                _positions[i] = _enemies[i].Position;
            }
            var spacingSqr = SeparationSpacing * SeparationSpacing;
            for (var i = 0; i < count; i++)
            {
                var enemy = _enemies[i];
                if (enemy.IsDead)
                {
                    continue;
                }
                var self = _positions[i];
                var push = Vector2.zero;
                for (var j = 0; j < count; j++)
                {
                    if (j == i)
                    {
                        continue;
                    }
                    var away = self - _positions[j];
                    var sqr = away.sqrMagnitude;
                    if (sqr < spacingSqr && sqr > 0.0001f)
                    {
                        var distance = Mathf.Sqrt(sqr);
                        push += away / distance * (SeparationSpacing - distance);
                    }
                }
                var fromWolf = self - wolf;
                var wolfSqr = fromWolf.sqrMagnitude;
                if (wolfSqr < WolfSpacing * WolfSpacing && wolfSqr > 0.0001f)
                {
                    var distance = Mathf.Sqrt(wolfSqr);
                    push += fromWolf / distance * ((WolfSpacing - distance) * 2f);
                }
                enemy.Step(deltaTime, wolf, push * SeparationPush);
            }
        }

        private void StepMouths(float deltaTime)
        {
            if (_mouthWindup > 0f)
            {
                _mouthWindup -= deltaTime;
                if (_mouthWindup > 0f)
                {
                    DrawMouthWindup();
                    return;
                }
                _mouthWindup = 0f;
                Burst();
                return;
            }
            if (!_spitting)
            {
                return;
            }
            _packTimer -= deltaTime;
            if (_packTimer > 0f)
            {
                return;
            }
            _packTimer = Mathf.Lerp(_packIntervalStart, _packIntervalMin, Mathf.Clamp01(_clock / _nightSeconds));
            OpenMouths();
        }

        private void OpenMouths()
        {
            _mouthWindup = _mouthWindupSeconds;
            _sfx.Play(_groanClip, 0.7f, Random.Range(0.95f, 1.05f));
            DrawMouthWindup();
        }

        private void DrawMouthWindup()
        {
            var winding = _mouthWindup > 0f;
            var t = Mathf.Clamp01(1f - _mouthWindup / _mouthWindupSeconds);
            var color = winding ? Color.Lerp(Theme.NodeDimColor, Theme.EmberEyeColor, t) : Theme.NodeDimColor;
            var scale = MouthScale * (winding ? 1f + MouthSwell * t : 1f);
            for (var i = 0; i < _mouthSprites.Length; i++)
            {
                _mouthSprites[i].color = color;
                _mouthSprites[i].transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void Burst()
        {
            DrawMouthWindup();
            _burstRingTimer = BurstRingSeconds;
            DrawBurstRings();
            _sfx.Play(_burstClip, 0.8f, Random.Range(0.95f, 1.05f));
            var hit = 0;
            if (!_wolf.IsInvulnerable && TryNearMouth(_wolf.transform.position, _burstRadius, out var away))
            {
                _wolf.Throw(away * _burstThrow);
                _wolf.TakeHit(_burstDamage);
                _shake.Add(0.25f);
                hit = 1;
            }
            Mark("burst", hit);
            if (!_over)
            {
                SpawnPacks();
            }
        }

        private void SpawnPacks()
        {
            var spawned = 0;
            for (var i = 0; i < _mouths.Length; i++)
            {
                for (var j = 0; j < _packSize && _enemies.Count < _maxAlive; j++)
                {
                    if (SpawnEnemyAt(_mouths[i] + Random.insideUnitCircle * PackSpread, _enemyHealth) != null)
                    {
                        spawned++;
                    }
                }
            }
            Mark("pack", spawned);
        }

        private bool TryNearMouth(Vector2 position, float radius, out Vector2 away)
        {
            var radiusSqr = radius * radius;
            for (var i = 0; i < _mouths.Length; i++)
            {
                var fromMouth = position - _mouths[i];
                var sqr = fromMouth.sqrMagnitude;
                if (sqr > radiusSqr)
                {
                    continue;
                }
                away = sqr > 0.0001f ? fromMouth / Mathf.Sqrt(sqr) : Vector2.down;
                return true;
            }
            away = Vector2.zero;
            return false;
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
                _enemies.RemoveAt(i);
                _pool.Push(enemy);
            }
        }

        private void EndNight(bool fell)
        {
            if (_over)
            {
                return;
            }
            _over = true;
            Mark(fell ? "wolf_fell" : "matinas", _kills);
            Mark("risen", _fieldDead);
            var damage = Mathf.RoundToInt(_damageTaken);
            _endText = string.Format(fell ? Theme.WolfFellFormat : Theme.MatinasFormat, Theme.RisenLine(_fieldDead), _combo.Best, damage);
            _campMarker.enabled = false;
            _mouthWindup = 0f;
            DrawMouthWindup();
            _sfx.Play(_bellClip, 0.9f, fell ? 0.7f : 0.8f);
            _hudRefreshAt = 0f;
            TimeControl.Arbiter.SetPaused(this, true);
        }

        private void ShowSlash(Vector2 origin, Vector2 facing, bool finisher)
        {
            var size = _blowReach * 2f * (finisher ? 1.15f : 1f);
            _slash.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg));
            _slash.transform.localScale = new Vector3(size, size, 1f);
            _slash.color = finisher ? Theme.FinisherColor : Theme.SlashColor;
            _slash.enabled = true;
            _slashTimer = SlashSeconds;
        }

        private void ShowHowl(Vector2 origin)
        {
            _howlRing.transform.position = origin;
            _howlRingTimer = HowlRingSeconds;
            DrawHowlRing();
        }

        private void DrawHowlRing()
        {
            var t = 1f - Mathf.Clamp01(_howlRingTimer / HowlRingSeconds);
            var size = _howlRadius * 2f * (0.3f + 0.7f * (1f - (1f - t) * (1f - t)));
            _howlRing.transform.localScale = new Vector3(size, size, 1f);
            var color = Theme.HowlColor;
            color.a *= 1f - t * t;
            _howlRing.color = color;
            _howlRing.enabled = _howlRingTimer > 0f;
        }

        private void DrawBurstRings()
        {
            var t = 1f - Mathf.Clamp01(_burstRingTimer / BurstRingSeconds);
            var size = _burstRadius * 2f * (0.4f + 0.6f * (1f - (1f - t) * (1f - t)));
            var color = Theme.MouthBurstColor;
            color.a *= 1f - t * t;
            for (var i = 0; i < _burstRings.Length; i++)
            {
                _burstRings[i].transform.localScale = new Vector3(size, size, 1f);
                _burstRings[i].color = color;
                _burstRings[i].enabled = _burstRingTimer > 0f;
            }
        }

        private void ShowBanner(string text)
        {
            _banner = text;
            _bannerTimer = BannerSeconds;
        }

        private void PlaceCampMarker()
        {
            var halfExtents = new Vector2(_camera.orthographicSize * _camera.aspect - MarkerMargin, _camera.orthographicSize - MarkerMargin);
            var pinned = ScreenEdge.TryPin(_cameraFollow, halfExtents, CampPosition, out var position, out var degrees);
            _campMarker.enabled = pinned && !_over;
            if (_campMarker.enabled)
            {
                _campMarker.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, degrees));
            }
        }

        private void BuildNight()
        {
            EnsureCamera();
            _world = new GameObject(WorldName).transform;
            _world.SetParent(transform, false);
            ScatterDecor();
            BuildCamp();
            _mouthSprites = new SpriteRenderer[_mouths.Length];
            _burstRings = new SpriteRenderer[_mouths.Length];
            for (var i = 0; i < _mouths.Length; i++)
            {
                var mouth = CreateSprite(_world, Theme.NodeName, Shapes.Square, Theme.NodeDimColor, 2);
                mouth.transform.SetPositionAndRotation(_mouths[i], Quaternion.Euler(0f, 0f, 45f));
                mouth.transform.localScale = new Vector3(MouthScale, MouthScale, 1f);
                _mouthSprites[i] = mouth;
                var ring = CreateSprite(_world, "Burst", Shapes.Ring, Theme.MouthBurstColor, 12);
                ring.transform.position = _mouths[i];
                ring.enabled = false;
                _burstRings[i] = ring;
                for (var j = 0; j < OpeningPerMouth; j++)
                {
                    SpawnEnemyAt(_mouths[i] + Random.insideUnitCircle * 1.5f, _enemyHealth);
                }
            }
            _slash = CreateSprite(_world, "Slash", Shapes.Slash, Theme.SlashColor, 13);
            _slash.enabled = false;
            _howlRing = CreateSprite(_world, "Howl", Shapes.Ring, Theme.HowlColor, 12);
            _howlRing.enabled = false;
            _campMarker = CreateSprite(_world, Theme.CampMarkerName, Shapes.Arrow, Theme.MarkerColor, 20);
            _campMarker.transform.localScale = new Vector3(MarkerScale, MarkerScale, 1f);
            _campMarker.enabled = false;
            var wolfRoot = new GameObject(Theme.WolfName);
            wolfRoot.transform.SetParent(_world, false);
            wolfRoot.transform.localScale = new Vector3(WolfScale, WolfScale, 1f);
            var shadow = CreateSprite(wolfRoot.transform, "Shadow", Shapes.Circle, Theme.ShadowColor, 9);
            shadow.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            shadow.transform.localScale = new Vector3(1f, 0.4f, 1f);
            var rim = CreateSprite(wolfRoot.transform, "Rim", Shapes.Circle, Theme.WolfRimColor, 10);
            rim.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
            var body = CreateSprite(wolfRoot.transform, "Body", Shapes.Circle, Theme.WolfColor, 11);
            var muzzle = CreateSprite(wolfRoot.transform, "Muzzle", Shapes.Arrow, Theme.WolfMuzzleColor, 12);
            muzzle.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            _wolf = wolfRoot.AddComponent<Wolf>();
            _wolf.Init(this, body, muzzle.transform, _wolfMaxHealth, _dashCharges, _dashRefillSeconds, _howlRefillSeconds);
            _cameraFollow = new Vector3(0f, 0f, -10f);
            _packTimer = _firstPackSeconds;
            ShowBanner(Theme.NightBanner);
        }

        private void BuildCamp()
        {
            var light = CreateSprite(_world, Theme.ArmyLightName, Shapes.Circle, Theme.CampLightColor, -5);
            light.transform.position = CampPosition;
            light.transform.localScale = new Vector3(9f, 9f, 1f);
            var cart = CreateSprite(_world, Theme.CarroccioName, Shapes.Square, Theme.CarroccioColor, 3);
            cart.transform.position = CampPosition;
            cart.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
            var lamp = CreateSprite(_world, Theme.LanternName, Shapes.Circle, Theme.LanternColor, 4);
            lamp.transform.position = CampPosition + new Vector2(0.55f, 0.55f);
            lamp.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
        }

        private void ScatterDecor()
        {
            for (var i = 0; i < DecorCount; i++)
            {
                var stone = CreateSprite(_world, "Stone", Shapes.Circle, Theme.NightDecorColor, -8);
                stone.transform.position = Random.insideUnitCircle * DecorRadius;
                var size = Random.Range(0.3f, 1.4f);
                stone.transform.localScale = new Vector3(size, size * 0.7f, 1f);
            }
        }

        private NightEnemy CreateEnemy()
        {
            var root = new GameObject(Theme.EnemyName);
            root.transform.SetParent(_world, false);
            root.transform.localScale = new Vector3(EnemyScale, EnemyScale, 1f);
            var shadow = CreateSprite(root.transform, "Shadow", Shapes.Circle, Theme.ShadowColor, 3);
            shadow.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            shadow.transform.localScale = new Vector3(1f, 0.4f, 1f);
            var body = CreateSprite(root.transform, "Body", Shapes.Circle, Theme.EnemyColor, 5);
            var rim = CreateSprite(body.transform, "Rim", Shapes.Circle, Color.white, 4);
            rim.transform.localScale = new Vector3(1.22f, 1.22f, 1f);
            var enemy = root.AddComponent<NightEnemy>();
            enemy.Build(this, body, rim);
            return enemy;
        }

        private void EnsureCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                _camera = cameraObject.AddComponent<Camera>();
            }
            _camera.orthographic = true;
            _camera.orthographicSize = CameraSize;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Theme.NightGroundColor;
            if (_camera.GetComponent<AudioListener>() == null)
            {
                _camera.gameObject.AddComponent<AudioListener>();
            }
        }

        private void BuildSounds()
        {
            _sfx = SfxPlayer.Create(transform, SfxVoices);
            _sfx.Volume = 0.55f;
            if (_bellClip != null)
            {
                return;
            }
            _hitClip = SfxSynth.ToClip("Bite", SfxSynth.Mix(SfxSynth.Noise(0.07f, 45f, 0.5f, 13), 0.6f, SfxSynth.Tone(200f, 90f, 0.07f, 40f), 0.4f));
            _finisherClip = SfxSynth.ToClip("Maul", SfxSynth.Mix(SfxSynth.Noise(0.13f, 24f, 0.62f, 17), 0.5f, SfxSynth.Tone(150f, 55f, 0.14f, 20f), 0.5f));
            _swingClip = SfxSynth.ToClip("Swing", SfxSynth.Noise(0.09f, 30f, 0.9f, 19));
            _dashClip = SfxSynth.ToClip("Lunge", SfxSynth.Noise(0.16f, 16f, 0.93f, 29));
            _hurtClip = SfxSynth.ToClip("Hurt", SfxSynth.Mix(SfxSynth.Tone(260f, 120f, 0.15f, 16f), 0.6f, SfxSynth.Noise(0.15f, 18f, 0.6f, 53), 0.4f));
            _killClip = SfxSynth.ToClip("Fall", SfxSynth.Mix(SfxSynth.Tone(110f, 48f, 0.22f, 12f), 0.7f, SfxSynth.Noise(0.22f, 14f, 0.8f, 61), 0.3f));
            var howl = SfxSynth.Mix(SfxSynth.Tone(330f, 470f, 1.2f, 1.4f), 0.65f, SfxSynth.Tone(165f, 235f, 1.2f, 1.4f), 0.35f);
            _howlClip = SfxSynth.ToClip("Howl", SfxSynth.Normalize(SfxSynth.Mix(howl, 1f, SfxSynth.Noise(1.2f, 3f, 0.97f, 71), 0.12f), 0.9f));
            _raspClip = SfxSynth.ToClip("Rasp", SfxSynth.Mix(SfxSynth.Noise(0.11f, 24f, 0.2f, 89), 0.7f, SfxSynth.Tone(540f, 330f, 0.11f, 22f), 0.3f));
            _groanClip = SfxSynth.ToClip("Groan", SfxSynth.Mix(SfxSynth.Tone(70f, 125f, 0.45f, 0.5f), 0.55f, SfxSynth.Noise(0.45f, 1f, 0.96f, 101), 0.45f));
            _burstClip = SfxSynth.ToClip("Burst", SfxSynth.Mix(SfxSynth.Noise(0.3f, 10f, 0.8f, 97), 0.65f, SfxSynth.Tone(95f, 40f, 0.3f, 10f), 0.35f));
            _bellClip = SfxSynth.ToClip("Bell", SfxSynth.Partials(196f, BellRatios, BellGains, 3f, 0.9f));
        }

        private static SpriteRenderer CreateSprite(Transform parent, string spriteName, Sprite sprite, Color color, int order)
        {
            var child = new GameObject(spriteName);
            child.transform.SetParent(parent, false);
            var spriteRenderer = child.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = Shapes.SpriteMaterial;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;
            return spriteRenderer;
        }
    }
}
