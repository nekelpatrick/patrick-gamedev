using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class DemoGame : MonoBehaviour
    {
        private const float ChoiceDebounce = 0.35f;
        private const float ChoiceDelay = 0.55f;
        private const float CameraLookupEvery = 1f;
        private const float ObstacleRefreshEvery = 2f;

        private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);
        private static readonly Vector2[] FallbackMouths = { new Vector2(-22f, 18f), new Vector2(22f, 16f), new Vector2(0f, 26f) };
        private static readonly UnitKind[] RecruitKinds = { UnitKind.Templar, UnitKind.Crossbowman, UnitKind.Chaplain };

        [SerializeField] private int _firstWave = 14;
        [SerializeField] private int _waveGrowth = 10;
        [SerializeField] private float _waveSeconds = 16f;
        [SerializeField] private float _firstWaveDelay = 1.5f;
        [SerializeField] private int _maxAlive = 160;
        [SerializeField] private float _spawnPerSecond = 14f;
        [SerializeField] private int _fundidorWave = 2;
        [SerializeField] private int _bigornaWave = 3;
        [SerializeField] private int _maxBigornasPerWave = 4;
        [SerializeField] private float _caoShare = 0.22f;
        [SerializeField] private float _caoNightShare = 0.35f;
        [SerializeField] private float _fundidorShare = 0.12f;
        [SerializeField] private float _mouthMaxHealth = 1500f;
        [SerializeField] private float _mouthReach = 1.8f;
        [SerializeField] private float _mouthReopenSeconds = 30f;
        [SerializeField] private float _mouthRustRadius = 10f;
        [SerializeField] private float _cleanseRadius = 14f;
        [SerializeField] private float _cleanseSeconds = 2.5f;
        [SerializeField] private float _collapseRadius = 7f;
        [SerializeField] private float _collapseDamage = 80f;
        [SerializeField] private int _mouthXp = 10;
        [SerializeField] private float _dayLength = 150f;
        [SerializeField] private float _nightLength = 90f;
        [SerializeField] private float _blendSeconds = 4f;
        [SerializeField] private int[] _levelSteps = { 10, 25, 45, 70 };
        [SerializeField] private int _levelStepAfter = 30;
        [SerializeField] private float _choiceSeconds = 6f;
        [SerializeField] private float _choiceTimeScale = 0.3f;
        [SerializeField] private float _autopilotPickSeconds = 1.2f;
        [SerializeField] private float _comboWindow = 2.2f;
        [SerializeField] private int _maxAllies = 16;
        [SerializeField] private float _xpFallbackSeconds = 3.5f;
        [SerializeField] private int _seed = 1207;

        private DemoContext _context;
        private SeededRandom _random;
        private ComboCounter _combo;
        private GameMaterials _materials;
        private Roster _roster;
        private Combat _combat;
        private Projectiles _projectiles;
        private CommanderControl _commander;
        private ArmyBrain _army;
        private HordeBrain _horde;
        private GameHud _hud;
        private GameInput _input;
        private Autopilot _autopilot;
        private Unit _hero;
        private Camera _camera;
        private Transform _cameraTransform;
        private Action<int> _onMote;
        private Vector2[] _mouthCenters;
        private float[] _mouthHealth;
        private float[] _mouthReopenAt;
        private bool[] _mouthOpen;
        private Vector2 _camp;
        private float _cameraLookupAt;
        private float _obstacleRefreshAt;
        private float _phaseTime;
        private float _nightBlend;
        private float _waveTimer;
        private float _spawnBudget;
        private float _choiceAt;
        private float _choiceOpenedAt;
        private float _xpDeadline;
        private int _mouthCount;
        private int _mouthCursor;
        private int _wave;
        private int _queued;
        private int _bigornasDue;
        private int _kills;
        private int _xp;
        private int _pendingXp;
        private int _pendingLevels;
        private int _choiceFocus = 1;
        private int _choiceClosedFrame = -1;
        private bool _built;
        private bool _virtualMouths;
        private bool _choosing;
        private bool _pendingTransform;

        public Transform Commander { get; private set; }

        public int AliveEnemies { get; private set; }

        public int AliveAllies { get; private set; }

        public bool IsNight { get; private set; }

        public int Level { get; private set; } = 1;

        internal float MouthReach => _mouthReach;

        internal Vector2 RallyPoint => IsNight ? _camp : ArmyCenter();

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
            _projectiles = new Projectiles(_roster, _combat, _random, _materials, transform);
            _commander = gameObject.AddComponent<CommanderControl>();
            _army = gameObject.AddComponent<ArmyBrain>();
            _horde = gameObject.AddComponent<HordeBrain>();
            _hud = gameObject.AddComponent<GameHud>();
            _army.Setup(_roster, _combat, _projectiles, _random);
            _horde.Setup(context, _roster, _combat, _projectiles, _random);
            var arena = context.Arena;
            var spawn = arena != null ? Flat(arena.PlayerSpawn) : Vector2.zero;
            _camp = arena != null ? Flat(arena.CampPosition) : spawn + new Vector2(0f, -4f);
            var anchor = new GameObject("Commander").transform;
            anchor.SetParent(transform, false);
            _hero = _commander.Setup(this, context, _roster, _combat, anchor, spawn);
            Commander = anchor;
            if (context.CameraRig != null)
            {
                context.CameraRig.Follow(anchor);
            }
            _army.Recruit(UnitKind.Templar, spawn + new Vector2(-1.4f, -2f), false);
            _army.Recruit(UnitKind.Templar, spawn + new Vector2(1.4f, -2f), false);
            _army.Recruit(UnitKind.Crossbowman, spawn + new Vector2(0f, -3.5f), false);
            var army = Mathf.Clamp(CommandLine.Int("-army", 3), 3, _maxAllies);
            for (var i = 3; i < army; i++)
            {
                var angle = i * 2.4f;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2.2f + 0.25f * i);
                _army.Recruit(RecruitKinds[i % RecruitKinds.Length], spawn + offset, false);
            }
            AliveAllies = army;
            var horde = CommandLine.Int("-horde", 0);
            if (horde > 0)
            {
                _firstWave = Mathf.Min(horde, _maxAlive);
                _spawnPerSecond = Mathf.Max(_spawnPerSecond, _firstWave / 4f);
            }
            BuildMouths();
            var portraits = new Texture[RecruitKinds.Length];
            for (var i = 0; i < RecruitKinds.Length; i++)
            {
                portraits[i] = Resources.Load<Texture2D>(DemoPaths.CharacterTexture(RecruitKinds[i]));
            }
            _hud.Build(portraits, _virtualMouths ? 0 : _mouthCount, Pick);
            _onMote = OnMoteArrived;
            _input = new GameInput();
            if (CommandLine.Has("-autopilot"))
            {
                _autopilot = new Autopilot(_roster, this);
            }
            _waveTimer = _firstWaveDelay;
            _built = true;
            if (IsNight || CommandLine.Has("-night"))
            {
                IsNight = false;
                ForceNight(true);
            }
            else
            {
                PushNight(0f);
            }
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

        internal void EnemyKilled(Unit unit)
        {
            AliveEnemies = Mathf.Max(0, AliveEnemies - 1);
            _kills++;
            SendMotes(unit.Chest, unit.Tuning.Xp);
        }

        internal void AllyKilled(Unit unit)
        {
            AliveAllies = Mathf.Max(0, AliveAllies - 1);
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
            _commander.Down(direction);
            _combo.Break();
            _hud.Banner(GameText.CommanderFell);
        }

        internal void CommanderRose()
        {
            _hud.Banner(GameText.CommanderRose);
        }

        internal bool NearestOpenMouth(Vector2 position, float radius, out Vector2 center)
        {
            center = position;
            if (_virtualMouths)
            {
                return false;
            }
            var best = radius * radius;
            var found = false;
            for (var i = 0; i < _mouthCount; i++)
            {
                if (!_mouthOpen[i])
                {
                    continue;
                }
                var sqr = (_mouthCenters[i] - position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    center = _mouthCenters[i];
                    found = true;
                }
            }
            return found;
        }

        internal int StrikeMouths(Vector2 origin, Vector2 facing, float reach, float arc, float damage)
        {
            if (_virtualMouths)
            {
                return 0;
            }
            var cosHalf = Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad);
            var hits = 0;
            for (var i = 0; i < _mouthCount; i++)
            {
                if (!_mouthOpen[i])
                {
                    continue;
                }
                var offset = _mouthCenters[i] - origin;
                var distance = offset.magnitude;
                if (distance > reach + _mouthReach)
                {
                    continue;
                }
                if (distance > _mouthReach && Vector2.Dot(offset / distance, facing) < cosHalf)
                {
                    continue;
                }
                hits++;
                _mouthHealth[i] -= damage;
                _combo.Hit(Time.time);
                var center = new Vector3(_mouthCenters[i].x, 0.4f, _mouthCenters[i].y);
                var push = new Vector3(facing.x, 0.5f, facing.y);
                _combat.Effect(VfxKind.RustFlakes, center, push, 1.2f);
                _combat.Effect(VfxKind.Embers, center, Vector3.up, 0.8f);
                _combat.Sound(SfxKind.HitRust, center, 0.9f, 0.05f);
                if (_context.Arena != null)
                {
                    _context.Arena.SetMouthHealth(i, Mathf.Clamp01(_mouthHealth[i] / _mouthMaxHealth));
                }
                if (_mouthHealth[i] <= 0f)
                {
                    CloseMouth(i);
                }
            }
            return hits;
        }

        private static Vector2 Flat(Vector3 position)
        {
            return new Vector2(position.x, position.z);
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

        private void Recount()
        {
            var allies = 0;
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                if (order[i].Alive && order[i] != _hero)
                {
                    allies++;
                }
            }
            var enemies = 0;
            var horde = _roster.Horde;
            for (var i = 0; i < horde.Count; i++)
            {
                if (horde[i].Alive)
                {
                    enemies++;
                }
            }
            AliveAllies = allies;
            AliveEnemies = enemies;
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
            _roster.Sweep();
            _roster.Rebuild();
            ResolveCamera(realNow);
            _input.Read(_camera, realNow);
            if (_autopilot != null)
            {
                _autopilot.Drive(_input, _commander, deltaTime, now);
            }
            if (_input.ToggleNight)
            {
                ToggleNight();
            }
            TickPhase(deltaTime, real);
            TickChoice(realNow);
            var canAct = !_choosing && Time.frameCount != _choiceClosedFrame;
            _commander.Tick(_input, deltaTime, now, canAct);
            _army.Tick(deltaTime, now, _hero, _commander.IsDown, IsNight, _nightBlend, _camp);
            _horde.Tick(deltaTime, _hero, _commander.IsDown, IsNight);
            _roster.Step(deltaTime);
            _projectiles.Tick(deltaTime, _cameraTransform != null ? _cameraTransform.rotation : Quaternion.identity);
            _roster.TickDying(deltaTime);
            TickWaves(deltaTime);
            TickMouths(now);
            TickXp(now);
            if (now >= _obstacleRefreshAt)
            {
                _obstacleRefreshAt = now + ObstacleRefreshEvery;
                _roster.CacheObstacles();
            }
            Recount();
            RefreshHud(real, now);
        }

        private void OnDestroy()
        {
            _built = false;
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

        private void BuildMouths()
        {
            var arena = _context.Arena;
            var count = arena != null ? arena.MouthCount : 0;
            _virtualMouths = count <= 0;
            if (_virtualMouths)
            {
                count = FallbackMouths.Length;
            }
            _mouthCount = count;
            _mouthCenters = new Vector2[count];
            _mouthHealth = new float[count];
            _mouthReopenAt = new float[count];
            _mouthOpen = new bool[count];
            for (var i = 0; i < count; i++)
            {
                _mouthCenters[i] = _virtualMouths ? FallbackMouths[i] : Flat(arena.MouthPosition(i));
                _mouthHealth[i] = _mouthMaxHealth;
                _mouthOpen[i] = true;
                if (!_virtualMouths)
                {
                    arena.SetMouthHealth(i, 1f);
                }
            }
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

        private void ToggleNight()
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
            if (!IsNight && _phaseTime >= _dayLength)
            {
                BeginNight();
            }
            else if (IsNight && _phaseTime >= _nightLength)
            {
                BeginDay();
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
            if (!_choosing)
            {
                if (_pendingLevels > 0 && realNow >= _choiceAt)
                {
                    OpenChoice(realNow);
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
            if (AliveAllies >= _maxAllies)
            {
                _pendingLevels--;
                MendArmy();
                _hud.Banner(GameText.ArmyFull);
                return;
            }
            _choosing = true;
            _choiceOpenedAt = realNow;
            _choiceFocus = Suggest();
            _hud.ShowChoice(Level);
            _hud.SetChoice(_choiceFocus, 1f);
        }

        private void Pick(int index)
        {
            if (!_choosing || Time.unscaledTime - _choiceOpenedAt < ChoiceDebounce)
            {
                return;
            }
            index = Mathf.Clamp(index, 0, RecruitKinds.Length - 1);
            _choosing = false;
            _pendingLevels = Mathf.Max(0, _pendingLevels - 1);
            _choiceClosedFrame = Time.frameCount;
            _hud.HideChoice();
            var unit = _army.Recruit(RecruitKinds[index], EdgeOfScreen(), true);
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
                return _roster.Clamp(hero + new Vector2(_random.Range(-6f, 6f), -12f));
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

        private Vector2 ScreenPoint(float x, float y, Vector2 fallback)
        {
            var ray = _camera.ViewportPointToRay(new Vector3(x, y, 0f));
            if (!Ground.Raycast(ray, out var enter))
            {
                return _roster.Clamp(fallback + new Vector2(0f, -12f));
            }
            var point = ray.GetPoint(enter);
            return _roster.Clamp(new Vector2(point.x, point.z));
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
            return count > 0 ? sum / count : _camp;
        }

        private void TickWaves(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            _waveTimer -= deltaTime;
            if (_waveTimer <= 0f)
            {
                _waveTimer += _waveSeconds;
                StartWave();
            }
            if (_queued <= 0)
            {
                _spawnBudget = 0f;
                return;
            }
            _spawnBudget = Mathf.Min(_spawnBudget + deltaTime * _spawnPerSecond, 4f);
            while (_spawnBudget >= 1f && _queued > 0 && AliveEnemies < _maxAlive)
            {
                var mouth = NextOpenMouth();
                if (mouth < 0)
                {
                    break;
                }
                _spawnBudget -= 1f;
                _queued--;
                SpawnEnemy(NextKind(), mouth);
            }
        }

        private void StartWave()
        {
            _wave++;
            var size = _firstWave + _waveGrowth * (_wave - 1);
            _queued = Mathf.Min(_queued + size, _maxAlive);
            _bigornasDue = _wave >= _bigornaWave ? Mathf.Min(_maxBigornasPerWave, 1 + (_wave - _bigornaWave) / 2) : 0;
            if (_wave == _fundidorWave)
            {
                _hud.Banner(GameText.WaveFundidores);
            }
            else if (_wave == _bigornaWave)
            {
                _hud.Banner(GameText.WaveBigornas);
            }
            if (_wave > 1 && _mouthCount > 0 && !_virtualMouths)
            {
                var mouth = _mouthCenters[_random.Range(0, _mouthCount)];
                _combat.Sound(SfxKind.Groan, new Vector3(mouth.x, 0f, mouth.y), 0.6f, 2f);
            }
        }

        private int NextOpenMouth()
        {
            for (var tries = 0; tries < _mouthCount; tries++)
            {
                _mouthCursor = (_mouthCursor + 1) % _mouthCount;
                if (_mouthOpen[_mouthCursor])
                {
                    return _mouthCursor;
                }
            }
            return -1;
        }

        private UnitKind NextKind()
        {
            if (_bigornasDue > 0 && (_random.Value() < 0.12f || _queued < _bigornasDue))
            {
                _bigornasDue--;
                return UnitKind.Bigorna;
            }
            var roll = _random.Value();
            var fundidor = _wave >= _fundidorWave ? _fundidorShare : 0f;
            if (roll < fundidor)
            {
                return UnitKind.Fundidor;
            }
            return roll < fundidor + (IsNight ? _caoNightShare : _caoShare) ? UnitKind.CaoDeFerro : UnitKind.Enferrujado;
        }

        private void SpawnEnemy(UnitKind kind, int mouth)
        {
            var center = _mouthCenters[mouth];
            var position = center + _random.OnUnitCircle() * _random.Range(0.8f, 2.2f);
            var unit = _horde.Spawn(kind, position, _hero.Position - position);
            AliveEnemies++;
            var big = kind == UnitKind.Bigorna;
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, big ? 1.8f : 0.9f);
            _combat.Effect(VfxKind.RustFlakes, unit.World + Vector3.up * 0.3f, Vector3.up, big ? 1.2f : 0.6f);
            if (big)
            {
                _combat.Sound(SfxKind.Groan, unit.World, 0.8f, 0.5f);
            }
        }

        private void TickMouths(float now)
        {
            if (_virtualMouths)
            {
                return;
            }
            for (var i = 0; i < _mouthCount; i++)
            {
                if (!_mouthOpen[i] && now >= _mouthReopenAt[i])
                {
                    ReopenMouth(i);
                }
            }
        }

        private void CloseMouth(int index)
        {
            _mouthOpen[index] = false;
            _mouthHealth[index] = 0f;
            _mouthReopenAt[index] = Time.time + _mouthReopenSeconds;
            var center = new Vector3(_mouthCenters[index].x, 0f, _mouthCenters[index].y);
            var arena = _context.Arena;
            if (arena != null)
            {
                arena.SetMouthHealth(index, 0f);
                arena.CloseMouth(index);
                arena.Shockwave(center, _collapseRadius + 2f, 14f);
            }
            if (_context.Rust != null)
            {
                _context.Rust.RemoveMouth(center);
                _context.Rust.Cleanse(center, _cleanseRadius, _cleanseSeconds);
            }
            _combat.Effect(VfxKind.MouthCollapse, center, Vector3.up, 1f);
            var vfx = _context.Vfx;
            _combat.Effect(VfxKind.CleanseRing, center, Vector3.up, vfx != null ? _cleanseRadius / vfx.CleanseRingRadius : 3f);
            if (_context.HitStop != null)
            {
                _context.HitStop.SlowMotion(0.25f, 1f);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.8f);
            }
            _combat.Sound(SfxKind.Bell, center, 1f, 0.2f);
            _combat.Sound(SfxKind.Cleanse, center, 1f, 0.2f);
            _combat.Sound(SfxKind.Break, center, 1f, 0.2f);
            BurnAround(_mouthCenters[index]);
            SendMotes(center + Vector3.up, _mouthXp);
            _hud.Banner(GameText.MouthClosed);
        }

        private void BurnAround(Vector2 center)
        {
            var horde = _roster.Horde;
            var radiusSqr = _collapseRadius * _collapseRadius;
            for (var i = 0; i < horde.Count; i++)
            {
                var unit = horde[i];
                if (!unit.Alive)
                {
                    continue;
                }
                var offset = unit.Position - center;
                var sqr = offset.sqrMagnitude;
                if (sqr > radiusSqr)
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                var direction = distance > 0.001f ? offset / distance : Vector2.up;
                var falloff = 1f - 0.5f * distance / _collapseRadius;
                _combat.Strike(unit, null, _collapseDamage * falloff, direction, 12f * falloff, 7f * falloff, 0.6f, false);
            }
        }

        private void ReopenMouth(int index)
        {
            _mouthOpen[index] = true;
            _mouthHealth[index] = _mouthMaxHealth;
            var center = new Vector3(_mouthCenters[index].x, 0f, _mouthCenters[index].y);
            var arena = _context.Arena;
            if (arena != null)
            {
                arena.OpenMouth(index);
                arena.SetMouthHealth(index, 1f);
            }
            if (_context.Rust != null)
            {
                _context.Rust.AddMouth(center, arena != null ? arena.MouthRadius : _mouthRustRadius);
            }
            _combat.Effect(VfxKind.RustFlakes, center + Vector3.up * 0.3f, Vector3.up, 2f);
            _combat.Effect(VfxKind.Dust, center, Vector3.up, 2.2f);
            _combat.Effect(VfxKind.Embers, center, Vector3.up, 1.2f);
            _combat.Sound(SfxKind.Groan, center, 1f, 0.3f);
            var near = (_mouthCenters[index] - _hero.Position).magnitude;
            if (near < 15f && _context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.3f * (1f - near / 15f));
            }
            _hud.Banner(GameText.MouthReopened);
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
            _pendingLevels++;
            if (!_choosing)
            {
                _choiceAt = Mathf.Max(_choiceAt, Time.unscaledTime + ChoiceDelay);
            }
            _combat.Effect(VfxKind.LevelUp, _hero.Chest, Vector3.up, 1.4f);
            _combat.Sound(SfxKind.LevelUp, _hero.World, 1f, 0.2f);
            _combat.Sound(SfxKind.Bell, _hero.World, 0.8f, 0.3f);
            if (_context.HitStop != null)
            {
                _context.HitStop.SlowMotion(0.35f, 0.5f);
            }
        }

        private void RefreshHud(float real, float now)
        {
            _hud.SetCommander(_commander.IsWolf, _hero.Health, _hero.MaxHealth);
            _hud.SetLevel(Level, LevelProgress());
            _hud.SetKills(_kills);
            _hud.SetCounts(AliveAllies, AliveEnemies, _wave);
            if (!_virtualMouths)
            {
                for (var i = 0; i < _mouthCount; i++)
                {
                    _hud.SetMouth(i, _mouthOpen[i], _mouthHealth[i] / _mouthMaxHealth, Mathf.CeilToInt(_mouthReopenAt[i] - now));
                }
            }
            _hud.SetHowl(_commander.IsWolf, Mathf.CeilToInt(_commander.HowlLeft));
            _hud.SetControls(IsNight, _input.UsingPad);
            _hud.SetCombo(_combo.Count(now));
            _hud.Tick(real, _combo.WindowLeft(now));
        }

        public int CleansedRegions { get; private set; }

        public void ForceCleanseRegion(int region)
        {
            CleansedRegions = UnityEngine.Mathf.Max(CleansedRegions, region + 1);
        }
    }
}
