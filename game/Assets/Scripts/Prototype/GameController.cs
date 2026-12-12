using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype
{
    [DefaultExecutionOrder(-100)]
    public class GameController : MonoBehaviour
    {
        private const string WorldName = "World";
        private const float RecruitScale = 0.7f;
        private const float EnemyScale = 0.8f;
        private const float BruteScale = 1.3f;
        private const float NodeCoreSize = 1.2f;
        private const float TendrilHalfWidth = 0.6f;
        private const float BurstSeconds = 0.35f;
        private const int HordeSpawnPerFrame = 200;
        private const int MaxCachedRecruits = 256;
        private const float AutopilotRadius = 7f;
        private const float AutopilotTurnSpeed = 0.35f;

        [Header("Leader")]
        [SerializeField] private float _leaderSpeed = 5f;
        [SerializeField] private float _leaderMaxHealth = 30f;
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
        [SerializeField] private float _spacingScale = 1f;

        [Header("Corruption")]
        [SerializeField] private float _firstNodeDelay = 6f;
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

        [Header("Progression")]
        [SerializeField] private int _firstLevelXp = 5;
        [SerializeField] private int _xpPerLevelStep = 4;

        [Header("Horde test")]
        [SerializeField] private int _hordeSize;
        [SerializeField] private bool _autopilot;

        private readonly List<Enemy> _enemies = new List<Enemy>(1024);
        private readonly Stack<Enemy> _enemyPool = new Stack<Enemy>(1024);
        private readonly List<CorruptionNode> _nodes = new List<CorruptionNode>(16);
        private readonly List<Recruit> _recruits = new List<Recruit>(64);
        private readonly int[] _armyCounts = new int[3];
        private readonly SpatialHash2D _hash = new SpatialHash2D(1f, 12, 4096);
        private readonly int[] _neighbors = new int[64];
        private readonly int[] _queryBuffer = new int[1024];
        private readonly Vector2[] _recruitPositions = new Vector2[MaxCachedRecruits];

        [System.NonSerialized] private bool _running;
        private Leader _leader;
        private Camera _camera;
        private Transform _world;
        private SpriteRenderer _burst;
        private GUIStyle _style;
        private GUIStyle _bigStyle;
        private Vector2 _leaderPosition;
        private int _cachedRecruits;
        private float _elapsed;
        private float _spawnTimer;
        private float _nodeTimer;
        private float _consecrateTimer;
        private float _burstTimer;
        private float _smoothedDelta = 1f / 60f;
        private float _autopilotAngle;
        private int _level;
        private int _xp;
        private int _xpToNext;
        private int _kills;
        private int _purged;
        private int _emissions;
        private int _pendingLevelUps;
        private bool _gameOver;
        private bool _showStats;

        public Leader Leader => _leader;
        public bool IsPaused => _pendingLevelUps > 0 || _gameOver;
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
            new GameObject("Game").AddComponent<GameController>();
        }

        private void Awake()
        {
            _hordeSize = CommandLine.Int("-horde", _hordeSize);
            _autopilot = _autopilot || CommandLine.Has("-autopilot");
        }

        public Hostile FindNearestHostile(Vector2 position, float maxRange)
        {
            Hostile best = null;
            var bestSqr = maxRange * maxRange;
            var index = _hash.Nearest(position, maxRange);
            if (index >= 0 && index < _enemies.Count)
            {
                best = _enemies[index];
                bestSqr = (_hash.PositionOf(index) - position).sqrMagnitude;
            }
            for (var i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (node.IsDead)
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

        public int DamageHostilesInRadius(Vector2 position, float radius, float damage)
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
            var rangeSqr = range * range;
            if (!_leader.IsDead && (_leaderPosition - position).sqrMagnitude <= rangeSqr)
            {
                if (_hordeSize <= 0)
                {
                    _leader.TakeDamage(damage);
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
            var target = new Vector2(Mathf.Cos(_autopilotAngle), Mathf.Sin(_autopilotAngle)) * AutopilotRadius;
            var toTarget = target - position;
            return toTarget.sqrMagnitude > 0.04f ? toTarget.normalized : Vector2.zero;
        }

        public void FireBolt(Vector2 from, Hostile target, float damage)
        {
            var bolt = CreateBody<Bolt>("Bolt", Shapes.Circle, Theme.BoltColor, from, 0.25f, 6);
            bolt.Init(target, damage);
        }

        public void Consecrate(Vector2 position)
        {
            if (_consecrateTimer > 0f)
            {
                return;
            }
            _consecrateTimer = _consecrateCooldown;
            _burst.transform.position = position;
            _burst.enabled = true;
            _burstTimer = BurstSeconds;
            DamageHostilesInRadius(position, _consecrateRadius, _consecrateDamage);
        }

        public CorruptionNode SpawnNode(Vector2 position, CorruptionNode parent)
        {
            var root = new GameObject(Theme.NodeName);
            root.transform.SetParent(_world, false);
            root.transform.position = position;
            var patch = CreateSprite(root.transform, "Patch", Shapes.Circle, Theme.CorruptionColor, -6);
            var core = CreateSprite(root.transform, "Core", Shapes.Circle, Theme.NodeColor, 3);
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
            node.Init(this, health, NodeCoreSize * 0.5f, patch.transform, core, tendril, parent, _nodeMaxRadius, _nodeGrowthPerSecond, _nodeEmitInterval, _nodeSeedInterval);
            _nodes.Add(node);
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
            if (_nodes.Count >= _maxNodes)
            {
                return;
            }
            SpawnNode(node.Position + RandomDirection() * (_nodeMaxRadius * Random.Range(1.3f, 1.7f)), node);
        }

        public void OnEnemyKilled(Enemy enemy)
        {
            _hash.Disable(enemy.HashIndex);
            _kills++;
            GainXp(1);
        }

        public void OnNodeKilled()
        {
            _purged++;
            GainXp(_nodeXp);
        }

        public void OnRecruitKilled(Recruit recruit)
        {
            _armyCounts[(int)recruit.Kind]--;
            Vector2 position = recruit.transform.position;
            if (!IsCorrupted(position))
            {
                return;
            }
            SpawnEnemy(position, Color.Lerp(Theme.RecruitColor(recruit.Kind), Theme.EnemyColor, 0.6f), recruit.MaxHealth, false);
        }

        public void OnLeaderDied()
        {
            _gameOver = true;
            Time.timeScale = 0f;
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
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                _showStats = !_showStats;
            }
            if (_gameOver)
            {
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                {
                    ResetRun();
                }
                return;
            }
            if (_pendingLevelUps > 0)
            {
                if (_autopilot)
                {
                    ChooseRecruit((RecruitKind)(_level % 3));
                }
                else
                {
                    ReadRecruitChoice(keyboard);
                }
                return;
            }
            var deltaTime = Time.deltaTime;
            _elapsed += deltaTime;
            _consecrateTimer -= deltaTime;
            TickBurst();
            StepHorde(deltaTime);
            _nodeTimer -= deltaTime;
            if (_nodeTimer <= 0f)
            {
                _nodeTimer = _nodeInterval;
                EruptNode();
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
            var cameraTransform = _camera.transform;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        }

        private void OnGUI()
        {
            if (!_running)
            {
                return;
            }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                _style.normal.textColor = Color.white;
                _bigStyle = new GUIStyle(_style) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            }
            var seconds = Mathf.FloorToInt(_elapsed);
            GUI.Label(new Rect(16, 12, 1400, 28), string.Format(Theme.HudFormat, Mathf.Max(0, Mathf.CeilToInt(_leader.Health)), _leaderMaxHealth, _level, _xp, _xpToNext, _kills, seconds / 60, seconds % 60), _style);
            GUI.Label(new Rect(16, 40, 1400, 28), $"{Theme.ArmyLabel}: {Theme.RecruitName(RecruitKind.Melee)} {_armyCounts[0]}   {Theme.RecruitName(RecruitKind.Ranged)} {_armyCounts[1]}   {Theme.RecruitName(RecruitKind.Aura)} {_armyCounts[2]}    {Theme.EnemiesLabel} {_enemies.Count}    {Theme.NodesLabel} {_nodes.Count} ({Theme.NodesClosedLabel} {_purged})", _style);
            GUI.Label(new Rect(16, 68, 1400, 28), PowerText(), _style);
            if (_showStats || _hordeSize > 0)
            {
                GUI.Label(new Rect(16, 96, 1400, 28), string.Format(Theme.StatsFormat, 1f / Mathf.Max(0.0001f, _smoothedDelta), _smoothedDelta * 1000f, _enemies.Count), _style);
            }
            GUI.Label(new Rect(16, Screen.height - 40, 1600, 28), Theme.Controls, _style);
            if (_gameOver)
            {
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), string.Format(Theme.GameOverFormat, seconds / 60, seconds % 60, _kills, _purged), _bigStyle);
            }
            else if (_pendingLevelUps > 0)
            {
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), Theme.LevelUpText, _bigStyle);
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
            _nodes.Clear();
            _recruits.Clear();
            _hash.Clear();
            for (var i = 0; i < _armyCounts.Length; i++)
            {
                _armyCounts[i] = 0;
            }
            _cachedRecruits = 0;
            _leaderPosition = Vector2.zero;
            _elapsed = 0f;
            _spawnTimer = 1f;
            _nodeTimer = _firstNodeDelay;
            _consecrateTimer = 0f;
            _burstTimer = 0f;
            _autopilotAngle = 0f;
            _level = 1;
            _xp = 0;
            _xpToNext = _firstLevelXp;
            _kills = 0;
            _purged = 0;
            _emissions = 0;
            _pendingLevelUps = 0;
            _gameOver = false;
            Time.timeScale = 1f;
            ScatterDecor();
            _burst = CreateSprite(_world, "Burst", Shapes.Circle, Theme.BurstColor, 8);
            _burst.enabled = false;
            _leader = CreateBody<Leader>(Theme.LeaderName, Shapes.Circle, Theme.LeaderColor, Vector2.zero, 1f, 10);
            _leader.Init(this, _leaderMaxHealth);
            SpawnRecruit(RecruitKind.Melee, Vector2.zero);
            SpawnRecruit(RecruitKind.Ranged, Vector2.zero);
            SpawnRecruit(RecruitKind.Aura, Vector2.zero);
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
        }

        private void CacheUnits()
        {
            _leaderPosition = _leader.transform.position;
            _cachedRecruits = Mathf.Min(_recruits.Count, MaxCachedRecruits);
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
                if (enemy.IsDead)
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
                var correction = Steering2D.Separation(_hash, i, position, enemy.Spacing * _spacingScale, _neighbors);
                enemy.Step(deltaTime, _leaderPosition, correction, IsCorrupted(position));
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
            _xp += amount;
            while (_xp >= _xpToNext)
            {
                _xp -= _xpToNext;
                _level++;
                _xpToNext += _xpPerLevelStep;
                _pendingLevelUps++;
            }
            if (_pendingLevelUps > 0)
            {
                Time.timeScale = 0f;
            }
        }

        private void TickBurst()
        {
            if (_burstTimer <= 0f)
            {
                return;
            }
            _burstTimer -= Time.deltaTime;
            var progress = 1f - Mathf.Clamp01(_burstTimer / BurstSeconds);
            var diameter = Mathf.Lerp(1f, _consecrateRadius * 2f, progress);
            _burst.transform.localScale = new Vector3(diameter, diameter, 1f);
            var color = Theme.BurstColor;
            color.a *= 1f - progress;
            _burst.color = color;
            if (_burstTimer <= 0f)
            {
                _burst.enabled = false;
            }
        }

        private void ReadRecruitChoice(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return;
            }
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                ChooseRecruit(RecruitKind.Melee);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                ChooseRecruit(RecruitKind.Ranged);
            }
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                ChooseRecruit(RecruitKind.Aura);
            }
        }

        private void ChooseRecruit(RecruitKind kind)
        {
            SpawnRecruit(kind, _leader.transform.position);
            _pendingLevelUps--;
            if (_pendingLevelUps == 0)
            {
                Time.timeScale = 1f;
            }
        }

        private void EruptNode()
        {
            if (_nodes.Count >= _maxNodes)
            {
                return;
            }
            Vector2 center = _leader.transform.position;
            SpawnNode(center + RandomDirection() * Random.Range(8f, 11f), null);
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

        private void SpawnEnemy(Vector2 position, Color color, float health, bool brute)
        {
            Enemy enemy;
            if (_enemyPool.Count > 0)
            {
                enemy = _enemyPool.Pop();
                enemy.gameObject.SetActive(true);
            }
            else
            {
                enemy = CreateBody<Enemy>(Theme.EnemyName, Shapes.Square, color, position, 1f, 4);
            }
            if (brute)
            {
                enemy.Spawn(this, position, color, BruteScale, health * 4f, _enemySpeed * 0.7f, _enemyContactDamage * 3f);
            }
            else
            {
                enemy.Spawn(this, position, color, EnemyScale, health, _enemySpeed, _enemyContactDamage);
            }
            _enemies.Add(enemy);
        }

        private void SpawnRecruit(RecruitKind kind, Vector2 position)
        {
            var recruit = CreateBody<Recruit>(Theme.RecruitName(kind), Shapes.Circle, Theme.RecruitColor(kind), position, RecruitScale, 5);
            recruit.Init(this, kind, _recruits.Count);
            _recruits.Add(recruit);
            _armyCounts[(int)kind]++;
            if (kind != RecruitKind.Aura)
            {
                return;
            }
            var aura = CreateSprite(recruit.transform, "Aura", Shapes.Circle, Theme.AuraColor, 1);
            var diameter = recruit.Range * 2f / RecruitScale;
            aura.transform.localScale = new Vector3(diameter, diameter, 1f);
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
