using System;
using System.Collections;
using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TechDemo
{
    public sealed class DemoGame : MonoBehaviour
    {
        private const float ChoiceDebounce = 0.35f;
        private const float ChoiceDelay = 0.55f;
        private const float CameraLookupEvery = 1f;
        private const float ObstacleRefreshEvery = 2f;
        private const float MapRetryEvery = 1f;
        private const float ShareEvery = 0.25f;
        private const float MaxSpawnBudget = 4f;

        private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);
        private static readonly UnitKind[] RecruitKinds = { UnitKind.Templar, UnitKind.Crossbowman, UnitKind.Chaplain };
        private static readonly UnitKind[] StartArmy = { UnitKind.Templar, UnitKind.Templar, UnitKind.Crossbowman, UnitKind.Chaplain };
        private static readonly Vector2[] StartOffsets = { new Vector2(-1.4f, -1.6f), new Vector2(1.4f, -1.6f), new Vector2(-0.2f, -2.8f), new Vector2(1f, -3.4f) };

        [SerializeField] private float[] _mouthMaxHealth = { 13000f, 8000f, 8000f };
        [SerializeField] private int[] _firstWave = { 14, 18, 22 };
        [SerializeField] private int[] _waveGrowth = { 6, 7, 8 };
        [SerializeField] private int[] _waveCap = { 62, 46, 54 };
        [SerializeField] private float[] _famintoShare = { 0.45f, 0.28f, 0.2f };
        [SerializeField] private float _firstWaveDelay = 6f;
        [SerializeField] private float _regionWaveDelay = 5f;
        [SerializeField] private float _waveLull = 4f;
        [SerializeField] private float _waveMaxGap = 24f;
        [SerializeField] private float _waveRelease = 0.25f;
        [SerializeField] private float _finaleAt = 0.45f;
        [SerializeField] private float _finaleHeavy = 1.25f;
        [SerializeField] private float _finaleLight = 0.35f;
        [SerializeField] private float _finaleQuiet = 18f;
        [SerializeField] private int _fallsAllowed = 3;
        [SerializeField] private float _fallMouthHeal = 0.2f;
        [SerializeField] private float _endScale = 0.05f;
        [SerializeField] private float _wonDelay = 3f;
        [SerializeField] private int _maxAlive = 160;
        [SerializeField] private float _spawnPerSecond = 14f;
        [SerializeField] private int _maxBigornasPerWave = 4;
        [SerializeField] private int[] _heraldWave = { 2, 2, 0 };
        [SerializeField] private float _fieldReach = 12f;
        [SerializeField] private UnitKind[] _heraldKind = { UnitKind.Fundidor, UnitKind.Bigorna, UnitKind.Bigorna };
        [SerializeField] private float _caoShare = 0.22f;
        [SerializeField] private float _caoNightShare = 0.35f;
        [SerializeField] private float _fundidorShare = 0.08f;
        [SerializeField] private float _mouthHitShare = 0.85f;
        [SerializeField] private float _mouthHitPad = 0.4f;
        [SerializeField] private int _mouthXp = 10;
        [SerializeField] private float _killBurnMin = 1.8f;
        [SerializeField] private float _killBurnMax = 2.5f;
        [SerializeField] private float _killBurnGap = 0.05f;
        [SerializeField] private float _killBurnRust = 0.25f;
        [SerializeField] private float _wallDustEvery = 0.35f;
        [SerializeField] private float _dayLength = 240f;
        [SerializeField] private float _nightLength = 90f;
        [SerializeField] private float _blendSeconds = 4f;
        [SerializeField] private int[] _levelSteps = { 40, 130, 280, 460, 680 };
        [SerializeField] private int _levelStepAfter = 240;
        [SerializeField] private float _levelFxGap = 1.2f;
        [SerializeField] private float _levelFxScale = 0.9f;
        [SerializeField] private float _choiceSeconds = 6f;
        [SerializeField] private float _choiceTimeScale = 0.3f;
        [SerializeField] private float _autopilotPickSeconds = 1.2f;
        [SerializeField] private float _comboWindow = 2.2f;
        [SerializeField] private int _maxAllies = 16;
        [SerializeField] private int _veteranLevels = 3;
        [SerializeField] private float _xpFallbackSeconds = 3.5f;
        [SerializeField] private int _prewarmPerFrame = 6;
        [SerializeField] private int _seed = 1207;
        [SerializeField] private float _survivorFireClear = 3f;
        [SerializeField] private float _dodgeLessonFill = 0.15f;
        [SerializeField] private bool _dayNight = false;
        [SerializeField] private bool _heralds = false;
        [SerializeField] private bool _dodgeLesson = false;

        private readonly float[] _mouthHealth = new float[WorldLayout.RegionCount];
        private readonly float[] _mouthHitRadius = new float[WorldLayout.RegionCount];
        private readonly bool[] _entered = new bool[WorldLayout.RegionCount];
        private readonly bool[] _pendingCleanse = new bool[WorldLayout.RegionCount];
        private readonly RecruitOption[] _options = new RecruitOption[RecruitKinds.Length];
        private readonly PaceLog _pace = new PaceLog();
        private WaveRhythm _rhythm;
        private DemoContext _context;
        private SeededRandom _random;
        private ComboCounter _combo;
        private GameMaterials _materials;
        private Roster _roster;
        private Combat _combat;
        private Projectiles _projectiles;
        private ThreatMarks _threats;
        private CommanderControl _commander;
        private ArmyBrain _army;
        private HordeBrain _horde;
        private Population _population;
        private RegionCleanse _cleanse;
        private CocoonSurvivor _survivor;
        private GameHud _hud;
        private GameInput _input;
        private Autopilot _autopilot;
        private Unit _hero;
        private Camera _camera;
        private Transform _cameraTransform;
        private Action<int> _onMote;
        private float _cameraLookupAt;
        private float _obstacleRefreshAt;
        private float _mapRetryAt;
        private float _shareAt;
        private float _phaseTime;
        private float _nightBlend;
        private float _spawnBudget;
        private float _runSeconds;
        private float _wonAt = -1f;
        private float _choiceAt;
        private float _choiceOpenedAt;
        private float _xpDeadline;
        private float _killBurnAt;
        private float _wallDustAt;
        private float _levelFxAt;
        private float _startTime;
        private float _burnAt = -1f;
        private int _awakeMin;
        private int _awakeMax;
        private int _heroRegion = -1;
        private int _waveRegion = -2;
        private int _hordeFirst;
        private int _wave;
        private int _waveAlive;
        private int _fieldAlive;
        private int _fieldNear;
        private int _heraldLobs;
        private int _soldiers;
        private int _falls;
        private int _menLost;
        private int _queued;
        private int _bigornasDue;
        private int _heraldAt = -1;
        private UnitKind _herald;
        private int _kills;
        private int _xp;
        private int _pendingXp;
        private int _pendingLevels;
        private int _choiceFocus = 1;
        private int _choiceClosedFrame = -1;
        private bool _built;
        private bool _started;
        private bool _burned;
        private bool _choosing;
        private bool _over;
        private bool _won;
        private bool _autoRecruit;
        private bool _pendingTransform;
        private bool _usedMove;
        private bool _usedAttack;
        private bool _usedDash;
        private bool _taughtDodge;

        public Transform Commander { get; private set; }

        public int AliveEnemies { get; private set; }

        public int AliveAllies { get; private set; }

        public bool IsNight { get; private set; }

        public int Level { get; private set; } = 1;

        public int CleansedRegions => _cleanse != null ? _cleanse.Count : PendingCount();

        internal int ObjectiveRegion
        {
            get
            {
                for (var r = 0; r < WorldLayout.RegionCount; r++)
                {
                    if (!_cleanse.IsCleansed(r))
                    {
                        return r;
                    }
                }
                return -1;
            }
        }

        internal Vector2 Beacon => _cleanse.Beacon;

        internal bool MouthHeld => _burnAt >= 0f && !_burned;

        internal bool CleanseBusy => _cleanse.Busy;

        internal CystWalls Walls => _cleanse != null ? _cleanse.Walls : null;

        internal Vector2 RallyPoint => IsNight ? _cleanse.Beacon : ArmyCenter();

        internal CocoonSurvivor Survivor => _survivor;

        internal ThreatMarks Threats => _threats;

        internal GameInput Input => _input;

        internal bool Warmed { get; private set; }

        internal bool Choosing => _choosing;

        internal int Recruits { get; private set; }

        public int OptionCount => _options.Length;

        public RecruitOption Option(int index)
        {
            return _options[Mathf.Clamp(index, 0, _options.Length - 1)];
        }

        public RunState Run => new RunState(_over, _won, _falls, _fallsAllowed, _runSeconds, _kills, _menLost);

        public ObjectiveState Objective
        {
            get
            {
                var region = _built ? ObjectiveRegion : -1;
                if (region < 0)
                {
                    return new ObjectiveState(-1, Vector3.zero, 0f, 0f);
                }
                var walls = Walls;
                if (walls != null && !IsAwake(region) && walls.Blocking(region, _hero.Position, out var wall, out var cyst))
                {
                    var reach = Mathf.Max(0f, (cyst - _hero.Position).magnitude - walls.HitRadius);
                    return new ObjectiveState(region, new Vector3(cyst.x, 0f, cyst.y), reach, walls.State(wall).Strength01, wall);
                }
                var distance = Mathf.Max(0f, (MouthCenter(region) - _hero.Position).magnitude - _mouthHitRadius[region]);
                return new ObjectiveState(region, WorldLayout.MouthPosition(region), distance, Mathf.Clamp01(_mouthHealth[region] / MouthMaxHealth(region)));
            }
        }

        internal bool Spared(Unit unit)
        {
            return unit == _hero && (_choosing || _over);
        }

        internal void GrantXp(int amount)
        {
            if (amount > 0)
            {
                GainXp(amount);
            }
        }

        public void Build(DemoContext context)
        {
            _context = context;
            NumberText.Warm();
            _random = new SeededRandom(CommandLine.Int("-seed", _seed));
            _combo = new ComboCounter(_comboWindow);
            _materials = new GameMaterials();
            _roster = new Roster(context, transform);
            _roster.CacheObstacles();
            _combat = new Combat(context, this, _roster, _combo);
            _threats = new ThreatMarks(_materials, transform);
            _projectiles = new Projectiles(_roster, _combat, _random, _materials, _threats, transform);
            _commander = gameObject.AddComponent<CommanderControl>();
            _army = gameObject.AddComponent<ArmyBrain>();
            _horde = gameObject.AddComponent<HordeBrain>();
            _population = gameObject.AddComponent<Population>();
            _cleanse = gameObject.AddComponent<RegionCleanse>();
            _hud = gameObject.AddComponent<GameHud>();
            _army.Setup(this, _roster, _combat, _projectiles, _random);
            _rhythm = new WaveRhythm(_waveLull, _waveMaxGap, _waveRelease, _finaleAt, _finaleHeavy, _finaleLight, _finaleQuiet);
            for (var i = 0; i < RecruitKinds.Length; i++)
            {
                var tuning = _army.TuningOf(RecruitKinds[i]);
                _options[i] = new RecruitOption(RecruitKinds[i], tuning.MaxHealth, tuning.Damage, tuning.Reach);
            }
            _horde.Setup(context, _roster, _combat, _projectiles, _threats, _random);
            var cleansed = Mathf.Clamp(CommandLine.Int("-cleansed", 0), 0, WorldLayout.RegionCount);
            for (var r = 0; r < cleansed; r++)
            {
                _pendingCleanse[r] = true;
            }
            var start = StartPoint(FirstPending());
            var film = FilmFlags.Current;
            if (film.StandIn)
            {
                start = FilmFlags.StandInPoint(film.FocusRegion);
            }
            var anchor = new GameObject("Commander").transform;
            anchor.SetParent(transform, false);
            _hero = _commander.Setup(this, context, _roster, _combat, anchor, start);
            Commander = anchor;
            if (context.CameraRig != null)
            {
                context.CameraRig.Follow(anchor);
            }
            RaiseArmy(start);
            var portraits = new Texture[RecruitKinds.Length];
            for (var i = 0; i < RecruitKinds.Length; i++)
            {
                portraits[i] = Resources.Load<Texture2D>(DemoPaths.Portrait(RecruitKinds[i]));
            }
            _hud.Build(portraits, Pick);
            _population.Setup(context, _roster, _horde, _combat, _random, transform, start);
            _cleanse.Setup(context, _roster, _combat, _army, _population, _hud);
            var instant = false;
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (_pendingCleanse[r])
                {
                    instant |= _cleanse.Instant(r, start);
                }
            }
            if (instant && context.Lighting != null)
            {
                context.Lighting.Settle();
            }
            if (cleansed > 0)
            {
                Veterans(cleansed, start);
            }
            InitMouths();
            _survivor = gameObject.AddComponent<CocoonSurvivor>();
            _survivor.Setup(context, _roster, _combat, _hud, transform, _hero, _cleanse.IsCleansed(_survivor.Region));
            var startRegion = WorldLayout.RegionAt(World(start));
            _population.Populate(startRegion, true);
            var horde = CommandLine.Int("-horde", 0);
            if (horde > 0)
            {
                _hordeFirst = Mathf.Min(horde, _maxAlive);
                _spawnPerSecond = Mathf.Max(_spawnPerSecond, _hordeFirst / 4f);
            }
            _burnAt = CommandLine.Has("-burnat") ? Mathf.Max(0f, CommandLine.Float("-burnat", 0f)) : -1f;
            _onMote = OnMoteArrived;
            _input = new GameInput();
            _autoRecruit = FilmFlags.Current.AutoRecruit;
            if (CommandLine.Has("-autopilot"))
            {
                _autopilot = new Autopilot(_roster, this);
            }
            _pace.Speaks = _autopilot != null;
            _built = true;
            TrackRegion();
            if (IsNight || (_dayNight && CommandLine.Has("-night")))
            {
                IsNight = false;
                ForceNight(true);
            }
            else
            {
                PushNight(0f);
            }
            if (CleansedRegions >= WorldLayout.RegionCount)
            {
                _hud.Banner(GameText.ValleyClean, true);
            }
            _hud.Title(WorldLayout.RegionName(_heroRegion), _cleanse.IsCleansed(_heroRegion));
            Recount();
            StartCoroutine(Warm());
        }

        public void ForceNight(bool night)
        {
            if (!_built)
            {
                IsNight = night;
                return;
            }
            if (night != IsNight)
            {
                if (night)
                {
                    BeginNight();
                }
                else
                {
                    BeginDay();
                }
            }
            _pendingTransform = false;
            _nightBlend = night ? 1f : 0f;
            PushNight(_nightBlend);
            if (night)
            {
                _commander.BecomeWolf(true);
            }
            else
            {
                _commander.BecomeMan(true);
            }
        }

        public void ForceCleanseRegion(int region)
        {
            if (region < 0 || region >= WorldLayout.RegionCount)
            {
                return;
            }
            if (!_built)
            {
                _pendingCleanse[region] = true;
                return;
            }
            if (_started)
            {
                KillMouth(region);
                return;
            }
            if (!_cleanse.Instant(region, _hero.Position))
            {
                return;
            }
            _mouthHealth[region] = 0f;
            if (_context.Lighting != null)
            {
                _context.Lighting.Settle();
            }
            Recount();
        }

        internal bool IsAwake(int region)
        {
            return region >= _awakeMin && region <= _awakeMax;
        }

        internal Vector2 MouthCenter(int region)
        {
            return Flat(WorldLayout.MouthPosition(region));
        }

        internal float MouthHitRadius(int region)
        {
            return _mouthHitRadius[Mathf.Clamp(region, 0, WorldLayout.RegionCount - 1)];
        }

        internal Vector2 WaitPoint(int region, Vector2 position)
        {
            var from = WorldLayout.RegionAt(World(position));
            var x = Mathf.Clamp(position.x, -18f * WorldLayout.Scale, 18f * WorldLayout.Scale);
            if (from < region)
            {
                for (var w = from; w < region; w++)
                {
                    if (!_cleanse.IsWallOpen(w))
                    {
                        return new Vector2(x, WorldLayout.WallZ(w) - 3f);
                    }
                }
            }
            else
            {
                for (var w = from - 1; w >= region; w--)
                {
                    if (!_cleanse.IsWallOpen(w))
                    {
                        return new Vector2(x, WorldLayout.WallZ(w) + 3f);
                    }
                }
            }
            return MouthCenter(region);
        }

        internal void EnemyKilled(Unit unit)
        {
            AliveEnemies = Mathf.Max(0, AliveEnemies - 1);
            _kills++;
            _pace.Beat(_runSeconds);
            if (_cleanse.Killing)
            {
                return;
            }
            SendMotes(unit.Chest, unit.Tuning.Xp);
            BurnKill(unit.Position);
        }

        internal void AllyKilled(Unit unit)
        {
            AliveAllies = Mathf.Max(0, AliveAllies - 1);
            _menLost++;
            var index = RecruitIndex(unit.Kind);
            if (index >= 0)
            {
                _hud.Banner(GameText.RecruitFallen[index]);
            }
            _combat.Sound(SfxKind.Bell, unit.World, 0.35f, 1f);
        }

        internal void OrderHurt(Unit unit, float damage)
        {
            if (unit != _hero)
            {
                return;
            }
            _combat.Sound(SfxKind.Hurt, unit.World, 0.7f, 0.2f);
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(Mathf.Min(0.3f, 0.06f + damage * 0.012f));
            }
        }

        internal void CommanderDowned(Vector2 direction)
        {
            if (_over || _commander.IsDown)
            {
                return;
            }
            _falls++;
            var cover = _falls < _fallsAllowed ? NearestMan() : null;
            _commander.Down(direction, cover == null);
            _combo.Break();
            _hud.Banner(GameText.CommanderFell);
            if (cover == null)
            {
                EndRun(false);
                return;
            }
            var away = cover.Position - _hero.Position;
            _combat.Kill(cover, away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down, 5f);
            HealObjective(_fallMouthHeal);
        }

        internal bool Dodged(in ThreatArea area)
        {
            if (_over || !_commander.TryDodge(area, Time.time))
            {
                return false;
            }
            _pace.Dodged(_runSeconds, Time.unscaledTime);
            return true;
        }

        internal void CommanderRose()
        {
            _hud.Banner(GameText.CommanderRose);
        }

        internal void BurnStrike(Vector2 position, float radius)
        {
            Burn(position, radius);
        }

        internal void BurnLantern(Vector2 position, float radius)
        {
            if (_survivor != null && _survivor.Releasing && SurvivorRescue.FireTooClose(position, radius, _survivor.ManPosition, _survivorFireClear))
            {
                return;
            }
            Burn(position, radius);
        }

        internal int StrikeSurvivor(Vector2 origin, Vector2 facing, float reach, float arc, float damage)
        {
            return _survivor.Strike(origin, facing, reach, arc, damage);
        }

        internal bool NearHeldSurvivor(Vector2 position, float radius, out Vector2 center)
        {
            return _survivor.NearHeld(position, radius, out center);
        }

        internal bool NearestOpenMouth(Vector2 position, float radius, out Vector2 center)
        {
            center = position;
            var best = radius * radius;
            var found = false;
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (_cleanse.IsCleansed(r) || !IsAwake(r))
                {
                    continue;
                }
                var mouth = MouthCenter(r);
                var sqr = (mouth - position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    center = mouth;
                    found = true;
                }
            }
            return found;
        }

        internal int StrikeMouths(Vector2 origin, Vector2 facing, float reach, float arc, float damage)
        {
            var cosHalf = Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad);
            var hits = 0;
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (_cleanse.IsCleansed(r) || !IsAwake(r))
                {
                    continue;
                }
                var center = MouthCenter(r);
                var hitRadius = _mouthHitRadius[r];
                var offset = center - origin;
                var distance = offset.magnitude;
                if (distance > reach + hitRadius)
                {
                    continue;
                }
                var toward = distance > 0.001f ? offset / distance : facing;
                if (distance > hitRadius && Vector2.Dot(toward, facing) < cosHalf)
                {
                    continue;
                }
                hits++;
                _mouthHealth[r] -= MouthHeld ? 0f : damage;
                _combo.Hit(Time.time);
                var rim = center - toward * Mathf.Min(distance, hitRadius * 0.8f);
                var at = new Vector3(rim.x, 0.4f, rim.y);
                var push = new Vector3(facing.x, 0.5f, facing.y);
                _combat.Effect(VfxKind.RustFlakes, at, push, 1.2f);
                _combat.Effect(VfxKind.Embers, at, Vector3.up, 0.4f);
                _combat.Sound(SfxKind.HitRust, at, 0.9f, 0.05f);
                if (_context.Arena != null)
                {
                    _context.Arena.SetMouthHealth(r, Mathf.Clamp01(_mouthHealth[r] / MouthMaxHealth(r)));
                    _context.Arena.HitMouth(r, Mathf.Clamp01(damage / 60f));
                }
                if (_mouthHealth[r] <= 0f)
                {
                    KillMouth(r);
                }
            }
            return hits;
        }

        private Unit NearestMan()
        {
            var order = _roster.Order;
            Unit best = null;
            var bestSqr = float.MaxValue;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (!unit.Alive || unit == _hero)
                {
                    continue;
                }
                var sqr = (unit.Position - _hero.Position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = unit;
                }
            }
            return best;
        }

        private void HealObjective(float share)
        {
            var region = ObjectiveRegion;
            if (region < 0 || share <= 0f)
            {
                return;
            }
            var max = MouthMaxHealth(region);
            _mouthHealth[region] = Mathf.Min(max, _mouthHealth[region] + max * share);
            if (_context.Arena != null)
            {
                _context.Arena.SetMouthHealth(region, _mouthHealth[region] / max);
            }
            _combat.Sound(SfxKind.Groan, WorldLayout.MouthPosition(region), 0.8f, 1f);
        }

        internal void EndRun(bool won)
        {
            if (_over)
            {
                return;
            }
            _over = true;
            _won = won;
            _queued = 0;
            _pendingLevels = 0;
            Halt(_roster.Order);
            Halt(_roster.Horde);
            if (_choosing)
            {
                _choosing = false;
                _hud.HideChoice();
            }
            if (_context.HitStop != null)
            {
                _context.HitStop.Hold(_endScale);
            }
            _combat.Sound(SfxKind.Bell, _hero.World, 1f, 0f);
        }

        private void TickWon(float realNow)
        {
            if (_over || _cleanse.Count < WorldLayout.RegionCount || _cleanse.Busy || PendingCount() >= WorldLayout.RegionCount)
            {
                return;
            }
            if (_wonAt < 0f)
            {
                _wonAt = realNow + _wonDelay;
            }
            else if (realNow >= _wonAt)
            {
                EndRun(true);
            }
        }

        private static void Halt(List<Unit> units)
        {
            for (var i = 0; i < units.Count; i++)
            {
                units[i].Move = Vector2.zero;
            }
        }

        private void Restart()
        {
            if (_context.HitStop != null)
            {
                _context.HitStop.Release();
            }
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(scene.name);
            }
        }

        private static Vector2 Flat(Vector3 position)
        {
            return new Vector2(position.x, position.z);
        }

        private static Vector3 World(Vector2 position)
        {
            return new Vector3(position.x, 0f, position.y);
        }

        private static int RecruitIndex(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Templar:
                    return 0;
                case UnitKind.Crossbowman:
                    return 1;
                case UnitKind.Chaplain:
                    return 2;
                default:
                    return -1;
            }
        }

        private static int Slot(int length, int region)
        {
            return Mathf.Clamp(region, 0, Mathf.Max(0, length - 1));
        }

        private static Vector2 StartPoint(int taken)
        {
            if (taken <= 0)
            {
                return Flat(WorldLayout.PlayerSpawn);
            }
            if (taken >= WorldLayout.RegionCount)
            {
                return new Vector2(0f, WorldLayout.RegionMinZ(WorldLayout.RegionCount - 1) + 12f * WorldLayout.Scale);
            }
            return new Vector2(0f, WorldLayout.RegionMinZ(taken) + 4f * WorldLayout.Scale);
        }

        private int FirstPending()
        {
            for (var r = 0; r < _pendingCleanse.Length; r++)
            {
                if (!_pendingCleanse[r])
                {
                    return r;
                }
            }
            return _pendingCleanse.Length;
        }

        private int PendingCount()
        {
            var count = 0;
            for (var r = 0; r < _pendingCleanse.Length; r++)
            {
                if (_pendingCleanse[r])
                {
                    count++;
                }
            }
            return count;
        }

        private float MouthShare(int region)
        {
            return Mathf.Clamp01(_mouthHealth[region] / MouthMaxHealth(region));
        }

        private float MouthMaxHealth(int region)
        {
            return _mouthMaxHealth.Length > 0 ? Mathf.Max(1f, _mouthMaxHealth[Slot(_mouthMaxHealth.Length, region)]) : 600f;
        }

        private void RaiseArmy(Vector2 start)
        {
            for (var i = 0; i < StartArmy.Length; i++)
            {
                _army.Recruit(StartArmy[i], _roster.ClampSide(start + StartOffsets[i], start.y, 0.4f), false);
            }
            var army = Mathf.Clamp(CommandLine.Int("-army", StartArmy.Length), StartArmy.Length, _maxAllies);
            for (var i = StartArmy.Length; i < army; i++)
            {
                var angle = i * 2.4f;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2.2f + 0.25f * i);
                _army.Recruit(RecruitKinds[i % RecruitKinds.Length], _roster.ClampSide(start + offset, start.y, 0.4f), false);
            }
        }

        private void Veterans(int cleansed, Vector2 start)
        {
            var levels = Mathf.Max(0, _veteranLevels * cleansed);
            Level += levels;
            _xp = Threshold(Level - 1);
            for (var level = 2; level <= Level; level++)
            {
                _commander.ApplyGain(GainPlan.ForLevel(level));
            }
            var room = _maxAllies - Mathf.Max(0, _roster.Order.Count - 1);
            var count = Mathf.Min(levels, room);
            for (var i = 0; i < count; i++)
            {
                var angle = i * 2.4f + 1.1f;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2.6f + 0.3f * i);
                _army.Recruit(RecruitKinds[i % RecruitKinds.Length], _roster.ClampSide(start + offset, start.y, 0.4f), false);
            }
        }

        private void InitMouths()
        {
            var arena = _context.Arena;
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                var center = WorldLayout.MouthPosition(r);
                var radius = WorldLayout.MouthRadius(r) * _mouthHitShare + _mouthHitPad;
                var obstacles = arena != null ? arena.ObstacleCount : 0;
                for (var i = 0; i < obstacles; i++)
                {
                    arena.GetObstacle(i, out var obstacle, out var obstacleRadius);
                    var dx = obstacle.x - center.x;
                    var dz = obstacle.z - center.z;
                    if (dx * dx + dz * dz < 2.25f)
                    {
                        radius = Mathf.Max(radius, obstacleRadius + 0.35f);
                    }
                }
                _mouthHitRadius[r] = radius;
                var alive = !_cleanse.IsCleansed(r);
                _mouthHealth[r] = alive ? MouthMaxHealth(r) : 0f;
                if (alive && arena != null)
                {
                    arena.SetMouthHealth(r, 1f);
                }
            }
        }

        private IEnumerator Warm()
        {
            yield return null;
            _roster.QueuePrewarm(UnitKind.Enferrujado, 24);
            _roster.QueuePrewarm(UnitKind.Faminto, 16);
            while (_roster.Warming)
            {
                _roster.PrewarmStep(_prewarmPerFrame);
                yield return null;
            }
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (_population.IsPopulated(r))
                {
                    continue;
                }
                _roster.QueuePrewarm(UnitKind.Faminto, _population.WanderersMax);
                while (_roster.Warming)
                {
                    _roster.PrewarmStep(_prewarmPerFrame);
                    yield return null;
                }
                _population.LayDead(r);
                yield return null;
            }
            _roster.QueuePrewarm(UnitKind.Enferrujado, 76);
            _roster.QueuePrewarm(UnitKind.Faminto, 30);
            _roster.QueuePrewarm(UnitKind.Aldeao, 7);
            _roster.QueuePrewarm(UnitKind.Aldea, 5);
            _roster.QueuePrewarm(UnitKind.CaoDeFerro, 36);
            _roster.QueuePrewarm(UnitKind.Fundidor, 14);
            _roster.QueuePrewarm(UnitKind.Bigorna, 8);
            _roster.QueuePrewarm(UnitKind.Templar, 6);
            _roster.QueuePrewarm(UnitKind.Crossbowman, 5);
            _roster.QueuePrewarm(UnitKind.Chaplain, 4);
            while (_roster.Warming)
            {
                _roster.PrewarmStep(_prewarmPerFrame);
                yield return null;
            }
            Warmed = true;
        }

        private void Recount()
        {
            var allies = 0;
            var soldiers = 0;
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (unit.Alive && unit != _hero)
                {
                    allies++;
                    if (unit.Kind != UnitKind.Aldeao && unit.Kind != UnitKind.Aldea)
                    {
                        soldiers++;
                    }
                }
            }
            var enemies = 0;
            var fromWave = 0;
            var field = 0;
            var near = 0;
            var reach = _fieldReach * _fieldReach;
            var center = _hero.Position;
            var horde = _roster.Horde;
            for (var i = 0; i < horde.Count; i++)
            {
                var unit = horde[i];
                if (unit.Alive)
                {
                    enemies++;
                    if (_wave > 0 && unit.Wave == _wave)
                    {
                        fromWave++;
                    }
                    if (unit.Region == _waveRegion)
                    {
                        field++;
                        if ((unit.Position - center).sqrMagnitude <= reach)
                        {
                            near++;
                        }
                    }
                }
            }
            AliveAllies = allies;
            AliveEnemies = enemies;
            _soldiers = soldiers;
            _waveAlive = fromWave;
            _fieldAlive = field;
            _fieldNear = near;
        }

        private void Update()
        {
            if (!_built)
            {
                return;
            }
            var deltaTime = Time.deltaTime;
            var now = Time.time;
            var real = Time.unscaledDeltaTime;
            var realNow = Time.unscaledTime;
            if (!_started)
            {
                _started = true;
                _startTime = realNow;
            }
            _roster.Sweep();
            _roster.Rebuild();
            ResolveCamera(realNow);
            _input.Read(_camera, realNow, _autopilot != null);
            if (_over && _input.Restart)
            {
                Restart();
                return;
            }
            TrackRegion();
            if (_autopilot != null)
            {
                _autopilot.Drive(_input, _commander, deltaTime, now);
            }
            _usedMove |=_input.Move.sqrMagnitude > 0.04f;
            _usedAttack |= _input.Attack;
            _usedDash |= _input.Dash;
            SteerCamera();
            TickPhase(deltaTime, real);
            TickChoice(realNow);
            var canAct = !_choosing && !_over && Time.frameCount != _choiceClosedFrame;
            _commander.Tick(_input, deltaTime, now, canAct);
            var fieldDelta = _over ? 0f : deltaTime;
            var marking = deltaTime > 0f;
            if (marking)
            {
                _threats.Begin();
            }
            _army.Tick(fieldDelta, now, _hero, _commander.IsDown, IsNight, _nightBlend, _cleanse.Beacon, _cleanse.BeaconRadius);
            _horde.Tick(fieldDelta, _hero, _commander.IsDown, IsNight, _awakeMin, _awakeMax);
            if (_horde.HeraldLobs != _heraldLobs)
            {
                _heraldLobs = _horde.HeraldLobs;
                _pace.HeraldLob(_runSeconds);
            }
            _roster.Step(deltaTime);
            if (_context.Rust != null)
            {
                _context.Rust.Sense(_roster.Order);
            }
            WallBump(now);
            _projectiles.Tick(deltaTime, _cameraTransform != null ? _cameraTransform.rotation : Quaternion.identity);
            if (marking)
            {
                _threats.End(_nightBlend);
                TeachDodge();
            }
            _roster.TickDying(deltaTime);
            TickBurnAt(realNow);
            _cleanse.Tick(deltaTime, _hero);
            _survivor.Tick(deltaTime, _cleanse.IsCleansed(_survivor.Region));
            TickWon(realNow);
            TickWaves(deltaTime);
            AliveEnemies += _population.Tick(fieldDelta, _hero, _commander.IsDown, _awakeMin, _awakeMax, SpawnRoom(_rhythm.Quiet, _maxAlive, AliveEnemies));
            TickXp(now);
            if (now >= _obstacleRefreshAt)
            {
                _obstacleRefreshAt = now + ObstacleRefreshEvery;
                _roster.CacheObstacles();
            }
            Recount();
            if (_waveRegion >= 0 && !_over)
            {
                _pace.Field(_waveRegion, _fieldNear, _fieldAlive, _rhythm.Quiet, _runSeconds);
            }
            if (!_over)
            {
                _runSeconds += real;
            }
            RefreshHud(real, now, realNow);
        }

        private void TeachDodge()
        {
            if (!_dodgeLesson || _taughtDodge || _over || !_threats.Threatened(_hero.Position, _hero.Radius, _dodgeLessonFill, out _))
            {
                return;
            }
            _taughtDodge = true;
            _hud.Banner(GameText.DodgeLesson);
            _pace.Lesson(_runSeconds);
        }

        private void OnDestroy()
        {
            _built = false;
            if (_threats != null)
            {
                _threats.Release();
                _threats = null;
            }
            if (_materials != null)
            {
                _materials.Release();
                _materials = null;
            }
        }

        private void ResolveCamera(float realNow)
        {
            if (_camera != null || realNow < _cameraLookupAt)
            {
                return;
            }
            _cameraLookupAt = realNow + CameraLookupEvery;
            var rig = _context.CameraRig;
            if (rig == null)
            {
                return;
            }
            _camera = rig.Camera;
            _cameraTransform = _camera != null ? _camera.transform : null;
        }

        private void SteerCamera()
        {
            var rig = _context.CameraRig;
            if (rig == null)
            {
                return;
            }
            var aim = _input.MouseAim ? new Vector2(_input.AimPoint.x, _input.AimPoint.z) - _hero.Position : Vector2.zero;
            var move = _commander.IsDown || _choosing ? Vector2.zero : _input.Move;
            rig.Steer(move, aim, _input.Zoom);
        }

        private void TrackRegion()
        {
            var region = WorldLayout.RegionAt(_hero.World);
            var min = region;
            while (min > 0 && _cleanse.IsWallOpen(min - 1))
            {
                min--;
            }
            var max = region;
            while (max < WorldLayout.RegionCount - 1 && _cleanse.IsWallOpen(max))
            {
                max++;
            }
            _awakeMin = min;
            _awakeMax = max;
            _population.Wake(min, max, _hero.Position);
            if (region == _heroRegion)
            {
                return;
            }
            _heroRegion = region;
            if (_entered[region])
            {
                return;
            }
            _entered[region] = true;
            if (_started)
            {
                _hud.Title(WorldLayout.RegionName(region), _cleanse.IsCleansed(region));
            }
        }

        private void KillMouth(int region)
        {
            if (_cleanse.IsCleansed(region))
            {
                return;
            }
            _mouthHealth[region] = 0f;
            if (_cleanse.Begin(region))
            {
                SendMotes(WorldLayout.MouthPosition(region) + Vector3.up, _mouthXp);
                _pace.Burned(region, _runSeconds, Level, _rhythm.Count, _commander.Dodges);
            }
        }

        private void TickBurnAt(float now)
        {
            if (_burned || _burnAt < 0f || now - _startTime < _burnAt)
            {
                return;
            }
            _burned = true;
            var region = ObjectiveRegion;
            if (region >= 0)
            {
                KillMouth(region);
            }
        }

        private bool Taken(Vector3 world)
        {
            return !_cleanse.IsCleansed(WorldLayout.RegionAt(world)) && !WorldLayout.InCamp(world);
        }

        private void Burn(Vector2 position, float radius)
        {
            _survivor.Burn(position, radius);
            var rust = _context.Rust;
            var world = World(position);
            if (rust != null && Taken(world))
            {
                rust.BurnPatch(world, radius);
            }
        }

        private void BurnKill(Vector2 position)
        {
            var now = Time.time;
            var rust = _context.Rust;
            if (rust == null || now < _killBurnAt)
            {
                return;
            }
            var world = World(position);
            if (!Taken(world) || rust.RustAt(world) < _killBurnRust)
            {
                return;
            }
            _killBurnAt = now + _killBurnGap;
            rust.BurnPatch(world, _random.Range(_killBurnMin, _killBurnMax));
        }

        private void WallBump(float now)
        {
            if (!_hero.AtWall || _hero.Move.sqrMagnitude < 1f || now < _wallDustAt)
            {
                return;
            }
            _wallDustAt = now + _wallDustEvery;
            var push = _hero.Move.y >= 0f ? 1f : -1f;
            var at = new Vector3(_hero.Position.x, 0f, _hero.Position.y + push * (_hero.Radius + 0.5f));
            _combat.Effect(VfxKind.Dust, at, new Vector3(0f, 0.5f, -push), 0.6f);
        }

        private void PushNight(float blend)
        {
            if (_context.Lighting != null)
            {
                _context.Lighting.SetNight(blend);
            }
            if (_context.Arena != null)
            {
                _context.Arena.SetNight(blend);
            }
            if (_context.Audio != null)
            {
                _context.Audio.SetNight(blend);
            }
        }

        public static bool NightTurns(bool cycles, bool night, float phaseTime, float dayLength, float nightLength, bool toggle)
        {
            if (!cycles)
            {
                return false;
            }
            return toggle || phaseTime >= (night ? nightLength : dayLength);
        }

        private void BeginNight()
        {
            IsNight = true;
            _phaseTime = 0f;
            _pendingTransform = true;
            _hud.Title(GameText.Dusk, false);
            _combat.Sound(SfxKind.Bell, _hero.World, 0.6f, 0.5f);
        }

        private void BeginDay()
        {
            IsNight = false;
            _phaseTime = 0f;
            _pendingTransform = true;
            _hud.Title(GameText.Dawn, true);
            _combat.Sound(SfxKind.Bell, _hero.World, 0.9f, 0.5f);
        }

        private void TickPhase(float deltaTime, float real)
        {
            _phaseTime += deltaTime;
            if (NightTurns(_dayNight, IsNight, _phaseTime, _dayLength, _nightLength, _input.ToggleNight))
            {
                if (IsNight)
                {
                    BeginDay();
                }
                else
                {
                    BeginNight();
                }
            }
            var target = IsNight ? 1f : 0f;
            if (!Mathf.Approximately(_nightBlend, target))
            {
                _nightBlend = Mathf.MoveTowards(_nightBlend, target, real / Mathf.Max(0.01f, _blendSeconds));
                PushNight(_nightBlend);
            }
            if (!_pendingTransform)
            {
                return;
            }
            if (IsNight && _nightBlend >= 0.35f)
            {
                _pendingTransform = false;
                _commander.BecomeWolf(true);
            }
            else if (!IsNight && _nightBlend <= 0.65f)
            {
                _pendingTransform = false;
                _commander.BecomeMan(true);
            }
        }

        private void TickChoice(float realNow)
        {
            if (_over)
            {
                return;
            }
            if (!_choosing)
            {
                if (_pendingLevels > 0 && realNow >= _choiceAt && !_cleanse.Busy)
                {
                    if (_autoRecruit)
                    {
                        AutoRecruit();
                    }
                    else
                    {
                        OpenChoice(realNow);
                    }
                }
                return;
            }
            if (_context.HitStop != null)
            {
                _context.HitStop.SlowMotion(_choiceTimeScale, 0.15f);
            }
            if (_input.Focus != 0)
            {
                _choiceFocus = (_choiceFocus + _input.Focus + RecruitKinds.Length) % RecruitKinds.Length;
            }
            var elapsed = realNow - _choiceOpenedAt;
            var pick = _input.Pick;
            if (pick < 0 && _input.Confirm)
            {
                pick = _choiceFocus;
            }
            if (_autopilot != null && elapsed >= _autopilotPickSeconds)
            {
                pick = Suggest();
            }
            if (pick < 0 && elapsed >= _choiceSeconds)
            {
                pick = _choiceFocus;
            }
            _hud.SetChoice(_choiceFocus, 1f - elapsed / _choiceSeconds);
            if (pick >= 0)
            {
                Pick(pick);
            }
        }

        private void OpenChoice(float realNow)
        {
            if (ArmyFull())
            {
                return;
            }
            _choosing = true;
            _choiceOpenedAt = realNow;
            _choiceFocus = Suggest();
            _hud.ShowChoice(GainPlan.OldestPending(Level, _pendingLevels));
            _hud.SetChoice(_choiceFocus, 1f);
        }

        private void AutoRecruit()
        {
            if (!ArmyFull())
            {
                Recruit(Suggest());
            }
        }

        private bool ArmyFull()
        {
            if (_soldiers < _maxAllies)
            {
                return false;
            }
            _pendingLevels--;
            MendArmy();
            _hud.Banner(GameText.ArmyFull);
            return true;
        }

        private void Pick(int index)
        {
            if (!_choosing || Time.unscaledTime - _choiceOpenedAt < ChoiceDebounce)
            {
                return;
            }
            _choosing = false;
            _choiceClosedFrame = Time.frameCount;
            _hud.HideChoice();
            Recruit(index);
        }

        private void Recruit(int index)
        {
            index = Mathf.Clamp(index, 0, RecruitKinds.Length - 1);
            _pendingLevels = Mathf.Max(0, _pendingLevels - 1);
            var unit = _army.Recruit(RecruitKinds[index], EdgeOfScreen(), true);
            Recruits++;
            AliveAllies++;
            _hud.Banner(GameText.RecruitArrivals[index]);
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, 1f);
            if (_pendingLevels > 0)
            {
                _choiceAt = Time.unscaledTime + ChoiceDelay;
            }
        }

        private int Suggest()
        {
            var templars = 0;
            var crossbowmen = 0;
            var chaplains = 0;
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (!unit.Alive)
                {
                    continue;
                }
                switch (unit.Kind)
                {
                    case UnitKind.Templar:
                        templars++;
                        break;
                    case UnitKind.Crossbowman:
                        crossbowmen++;
                        break;
                    case UnitKind.Chaplain:
                        chaplains++;
                        break;
                }
            }
            var templarNeed = templars / 2f;
            var crossbowNeed = crossbowmen / 1.3f;
            var chaplainNeed = chaplains / 0.8f;
            if (chaplainNeed <= templarNeed && chaplainNeed <= crossbowNeed)
            {
                return 2;
            }
            return templarNeed <= crossbowNeed ? 0 : 1;
        }

        private void MendArmy()
        {
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (unit.Alive && unit != _hero)
                {
                    unit.Health = unit.MaxHealth;
                    _combat.Effect(VfxKind.GoldSparks, unit.Chest, Vector3.up, 0.6f);
                }
            }
            if (!_commander.IsDown)
            {
                _hero.Health = Mathf.Min(_hero.MaxHealth, _hero.Health + _hero.MaxHealth * 0.5f);
            }
        }

        private Vector2 EdgeOfScreen()
        {
            var hero = _hero.Position;
            if (_camera == null)
            {
                return _roster.ClampSide(hero + new Vector2(_random.Range(-6f, 6f), -12f), hero.y, 0.4f);
            }
            var height = _random.Range(0.15f, 0.45f);
            var left = ScreenPoint(-0.05f, height, hero);
            var right = ScreenPoint(1.05f, height, hero);
            var leftCrowd = _roster.CountAround(left, 6f, Team.Rust);
            var rightCrowd = _roster.CountAround(right, 6f, Team.Rust);
            if (leftCrowd == rightCrowd)
            {
                return _random.Value() < 0.5f ? left : right;
            }
            return leftCrowd < rightCrowd ? left : right;
        }

        private Vector2 ScreenPoint(float x, float y, Vector2 hero)
        {
            var ray = _camera.ViewportPointToRay(new Vector3(x, y, 0f));
            if (!Ground.Raycast(ray, out var enter))
            {
                return _roster.ClampSide(hero + new Vector2(0f, -12f), hero.y, 0.4f);
            }
            var point = ray.GetPoint(enter);
            return _roster.ClampSide(new Vector2(point.x, point.z), hero.y, 0.4f);
        }

        private Vector2 ArmyCenter()
        {
            var order = _roster.Order;
            var sum = Vector2.zero;
            var count = 0;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (unit.Alive && unit != _hero)
                {
                    sum += unit.Position;
                    count++;
                }
            }
            return count > 0 ? sum / count : _cleanse.Beacon;
        }

        private void TickWaves(float deltaTime)
        {
            if (deltaTime <= 0f || _over)
            {
                return;
            }
            var region = ObjectiveRegion;
            if (region != _waveRegion)
            {
                _waveRegion = region;
                _queued = 0;
                _bigornasDue = 0;
                _heraldAt = -1;
                _spawnBudget = 0f;
                _rhythm.Reset(_wave == 0 ? _firstWaveDelay : _regionWaveDelay);
            }
            if (region < 0 || !IsAwake(region))
            {
                _spawnBudget = 0f;
                return;
            }
            _rhythm.Wound(MouthShare(region));
            var quiet = _rhythm.Quiet;
            if (_rhythm.Tick(deltaTime, _queued + _waveAlive))
            {
                StartWave(region);
            }
            else if (!quiet && _rhythm.Quiet)
            {
                _pace.Lull(region, _runSeconds, MouthShare(region));
            }
            if (_queued <= 0 || _rhythm.Quiet)
            {
                _spawnBudget = 0f;
                return;
            }
            _spawnBudget = SpawnBudget(_spawnBudget, deltaTime, _spawnPerSecond, AliveEnemies >= _maxAlive);
            while (_spawnBudget >= 1f && _queued > 0 && AliveEnemies < _maxAlive)
            {
                _spawnBudget -= 1f;
                _queued--;
                var kind = NextKind(region, out var herald);
                var unit = SpawnEnemy(kind, region);
                if (herald)
                {
                    unit.Herald = true;
                    _pace.Herald(kind, region, _runSeconds);
                }
            }
        }

        public static int SpawnRoom(bool quiet, int maxAlive, int alive)
        {
            return quiet ? 0 : Mathf.Max(0, maxAlive - alive);
        }

        public static float SpawnBudget(float budget, float deltaTime, float perSecond, bool atCap)
        {
            var next = Mathf.Min(budget + deltaTime * perSecond, MaxSpawnBudget);
            return atCap ? Mathf.Min(next, 1f) : next;
        }

        private void StartWave(int region)
        {
            _wave++;
            var first = _firstWave.Length > 0 ? _firstWave[Slot(_firstWave.Length, region)] : 12;
            var growth = _waveGrowth.Length > 0 ? _waveGrowth[Slot(_waveGrowth.Length, region)] : 8;
            var number = _rhythm.Count + 1;
            var cap = _waveCap.Length > 0 ? _waveCap[Slot(_waveCap.Length, region)] : _maxAlive;
            var grown = number == 1 && _hordeFirst > 0 ? _hordeFirst : WaveRhythm.Size(first, growth, number, cap);
            var shape = _rhythm.Shape;
            var size = _rhythm.Sized(grown, cap);
            _queued = Mathf.Min(_queued + size, _maxAlive);
            _rhythm.Started(size);
            _pace.Wave(region, number, size, _runSeconds, shape, MouthShare(region));
            _bigornasDue = region >= 2 ? Mathf.Min(_maxBigornasPerWave, 1 + (number - 1) / 2) : 0;
            _heraldAt = _heralds && HeraldDue(_heraldWave, region, number) && region < _heraldKind.Length ? Mathf.Max(0, _queued - size / 2) : -1;
            if (_heraldAt >= 0)
            {
                _herald = _heraldKind[region];
            }
            if (number == 1 && region == 1)
            {
                _hud.Banner(GameText.WaveFundidores);
            }
            else if (number == 1 && region == 2)
            {
                _hud.Banner(GameText.WaveBigornas);
            }
            _combat.Sound(SfxKind.Horn, _hero.World, 1f, 1f);
            _combat.Sound(SfxKind.Groan, WorldLayout.MouthPosition(region), 0.6f, 2f);
        }

        public static bool HeraldDue(int[] heraldWave, int region, int number)
        {
            return heraldWave != null && region >= 0 && region < heraldWave.Length && heraldWave[region] > 0 && heraldWave[region] == number;
        }

        private UnitKind NextKind(int region, out bool herald)
        {
            herald = _heraldAt >= 0 && _queued <= _heraldAt;
            if (herald)
            {
                _heraldAt = -1;
                AnnounceHerald(_herald);
                return _herald;
            }
            if (_bigornasDue > 0 && (_random.Value() < 0.12f || _queued < _bigornasDue))
            {
                _bigornasDue--;
                return UnitKind.Bigorna;
            }
            var roll = _random.Value();
            var faminto = _famintoShare.Length > 0 ? _famintoShare[Slot(_famintoShare.Length, region)] : 0.3f;
            if (roll < faminto)
            {
                return UnitKind.Faminto;
            }
            if (region < 1)
            {
                return UnitKind.Enferrujado;
            }
            roll -= faminto;
            if (roll < _fundidorShare)
            {
                return UnitKind.Fundidor;
            }
            roll -= _fundidorShare;
            return roll < (IsNight ? _caoNightShare : _caoShare) ? UnitKind.CaoDeFerro : UnitKind.Enferrujado;
        }

        private void AnnounceHerald(UnitKind kind)
        {
            if (kind == UnitKind.Fundidor)
            {
                _hud.Banner(GameText.HeraldFundidor);
            }
            else if (kind == UnitKind.Bigorna)
            {
                _hud.Banner(GameText.HeraldBigorna);
            }
        }

        private Vector2 SpawnSpot(int region, Vector2 mouth)
        {
            var radius = WorldLayout.MouthRadius(region);
            var arena = _context.Arena;
            var spot = mouth;
            for (var attempt = 0; attempt < SpawnRing.Tries; attempt++)
            {
                spot = _roster.ClampSide(SpawnRing.Spot(mouth, radius, _random.OnUnitCircle(), _random.Value(), attempt), mouth.y, 0.4f);
                if (arena == null || !arena.Blocked(new Vector3(spot.x, 0f, spot.y), SpawnRing.Clearance))
                {
                    break;
                }
            }
            return spot;
        }

        private Unit SpawnEnemy(UnitKind kind, int region)
        {
            var mouth = MouthCenter(region);
            var position = SpawnSpot(region, mouth);
            var unit = _horde.Spawn(kind, position, _hero.Position - position);
            unit.Region = region;
            unit.Wave = _wave;
            AliveEnemies++;
            var big = kind == UnitKind.Bigorna;
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, big ? 1.8f : 0.9f);
            _combat.Effect(VfxKind.RustFlakes, unit.World + Vector3.up * 0.3f, Vector3.up, big ? 1.2f : 0.6f);
            if (big)
            {
                _combat.Sound(SfxKind.Groan, unit.World, 0.8f, 0.5f);
            }
            return unit;
        }

        private void SendMotes(Vector3 from, int count)
        {
            if (count <= 0)
            {
                return;
            }
            _pendingXp += count;
            _xpDeadline = Time.time + _xpFallbackSeconds;
            if (_context.Vfx != null)
            {
                _context.Vfx.GoldStream(from, Commander, count, _onMote);
            }
        }

        private void OnMoteArrived(int value)
        {
            if (_pendingXp <= 0)
            {
                return;
            }
            var grant = Mathf.Clamp(value, 1, _pendingXp);
            _pendingXp -= grant;
            GainXp(grant);
        }

        private void TickXp(float now)
        {
            if (_pendingXp <= 0 || now < _xpDeadline)
            {
                return;
            }
            var grant = _pendingXp;
            _pendingXp = 0;
            GainXp(grant);
        }

        private void GainXp(int amount)
        {
            if (_over)
            {
                return;
            }
            _xp += amount;
            while (_xp >= Threshold(Level))
            {
                Level++;
                LevelUp();
            }
        }

        private int Threshold(int level)
        {
            if (level <= 0)
            {
                return 0;
            }
            var index = level - 1;
            if (index < _levelSteps.Length)
            {
                return _levelSteps[index];
            }
            var last = _levelSteps.Length > 0 ? _levelSteps[_levelSteps.Length - 1] : 0;
            return last + _levelStepAfter * (index - _levelSteps.Length + 1);
        }

        private float LevelProgress()
        {
            var from = Threshold(Level - 1);
            var to = Threshold(Level);
            return to > from ? (float)(_xp - from) / (to - from) : 0f;
        }

        private void LevelUp()
        {
            _pace.Leveled(Level, _runSeconds);
            _pendingLevels++;
            _commander.ApplyGain(GainPlan.ForLevel(Level));
            var realNow = Time.unscaledTime;
            if (!_choosing)
            {
                _choiceAt = Mathf.Max(_choiceAt, realNow + ChoiceDelay);
            }
            if (realNow >= _levelFxAt)
            {
                _levelFxAt = realNow + _levelFxGap;
                _combat.Effect(VfxKind.LevelUp, _hero.Chest, Vector3.up, _levelFxScale);
            }
            _combat.Sound(SfxKind.LevelUp, _hero.World, 1f, 0.2f);
            _combat.Sound(SfxKind.Bell, _hero.World, 0.8f, 0.3f);
            if (_context.HitStop != null && !_cleanse.Busy)
            {
                _context.HitStop.SlowMotion(0.35f, 0.5f);
            }
        }

        private void RefreshHud(float real, float now, float realNow)
        {
            _hud.SetCommander(_commander.IsWolf, _hero.Health, _hero.MaxHealth);
            _hud.SetLevel(Level, LevelProgress());
            _hud.SetCounts(_soldiers, AliveEnemies);
            _hud.SetHowl(_commander.IsWolf, Mathf.CeilToInt(_commander.HowlLeft));
            _hud.SetLessons(_input.UsingPad, _usedMove, _usedAttack, _usedDash);
            _hud.SetCombo(_combo.Count(now));
            RefreshMap(now, realNow);
            _hud.Tick(real, _combo.WindowLeft(now));
        }

        private void RefreshMap(float now, float realNow)
        {
            var map = _hud.Map;
            var rust = _context.Rust;
            if (!map.HasTexture && rust != null && realNow >= _mapRetryAt)
            {
                _mapRetryAt = realNow + MapRetryEvery;
                map.SetTexture(rust.MapTexture);
            }
            map.SetCommander(_hero.World);
            var pulse = WorldLayout.Pulse(now, 0f);
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                map.SetMouth(r, !_cleanse.IsCleansed(r), pulse);
            }
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                map.SetWall(w, !_cleanse.IsWallOpen(w));
            }
            if (realNow < _shareAt)
            {
                return;
            }
            _shareAt = realNow + ShareEvery;
            var share = _cleanse.Count >= WorldLayout.RegionCount ? 100 : rust != null ? Mathf.Clamp(Mathf.FloorToInt(rust.CleansedFraction * 100f), 0, 99) : 0;
            map.SetShare(share);
        }
    }
}
