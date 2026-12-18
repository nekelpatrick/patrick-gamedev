using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class Roster
    {
        private const float CellSize = 1.6f;
        private const float MaxRadius = 0.9f;
        private const float Gravity = 26f;
        internal const float GroundFriction = 22f;
        private const float AirFriction = 3.5f;
        private const float SeparationRate = 14f;
        private const float EdgeMargin = 1.4f;
        private const float SteerMargin = 0.45f;
        private const float LookAhead = 2.6f;
        private const float FaceDot = 0.9994f;
        private const float LandDustSpeed = 4.5f;
        private const float WallHalfDepth = 0.9f;
        private const float ObstacleCell = 4f;
        private const int WarmSlots = 16;

        private static readonly int KindCount = System.Enum.GetValues(typeof(UnitKind)).Length;

        private readonly DemoContext _context;
        private readonly Transform _parent;
        private readonly Stack<Unit>[] _pools;
        private readonly int[] _neighbors = new int[64];
        private readonly int[] _aimHits = new int[128];
        private readonly float[] _wallZ = new float[WorldLayout.WallCount];
        private readonly bool[] _wallClosed = new bool[WorldLayout.WallCount];
        private readonly UnitKind[] _warmKinds = new UnitKind[WarmSlots];
        private readonly int[] _warmCounts = new int[WarmSlots];
        private readonly int[] _obstacleStart;
        private readonly int[] _obstacleFill;
        private readonly int _obstacleColumns;
        private readonly int _obstacleRows;
        private readonly Vector2 _obstacleOrigin;
        private Unit[] _hashUnits = new Unit[512];
        private Vector2[] _obstacleCenters = new Vector2[0];
        private float[] _obstacleRadii = new float[0];
        private int[] _obstacleItems = new int[0];
        private int _obstacleCount;
        private int _warmHead;
        private int _warmTail;
        private int _nextId = 1;
        private int _frame;
        private Vector2 _min;
        private Vector2 _max;

        public Roster(DemoContext context, Transform parent)
        {
            _context = context;
            _parent = parent;
            _pools = new Stack<Unit>[KindCount];
            for (var i = 0; i < KindCount; i++)
            {
                _pools[i] = new Stack<Unit>(64);
            }
            var area = context.PlayArea;
            _min = new Vector2(area.min.x + EdgeMargin, area.min.z + EdgeMargin);
            _max = new Vector2(area.max.x - EdgeMargin, area.max.z - EdgeMargin);
            _obstacleOrigin = new Vector2(area.min.x, area.min.z);
            _obstacleColumns = Mathf.Max(1, Mathf.CeilToInt(area.size.x / ObstacleCell));
            _obstacleRows = Mathf.Max(1, Mathf.CeilToInt(area.size.z / ObstacleCell));
            _obstacleStart = new int[_obstacleColumns * _obstacleRows + 1];
            _obstacleFill = new int[_obstacleColumns * _obstacleRows];
            for (var w = 0; w < _wallZ.Length; w++)
            {
                _wallZ[w] = WorldLayout.WallZ(w);
                _wallClosed[w] = true;
            }
        }

        public List<Unit> Order { get; } = new List<Unit>(48);

        public List<Unit> Horde { get; } = new List<Unit>(256);

        public List<Unit> Dying { get; } = new List<Unit>(256);

        public SpatialHash2D Hash { get; } = new SpatialHash2D(CellSize, 10, 512);

        public Unit[] HashUnits => _hashUnits;

        public bool Warming => _warmHead != _warmTail;

        public void SetWallClosed(int wall, bool closed)
        {
            if (wall >= 0 && wall < _wallClosed.Length)
            {
                _wallClosed[wall] = closed;
            }
        }

        public void CacheObstacles()
        {
            var arena = _context.Arena;
            var count = arena != null ? arena.ObstacleCount : 0;
            if (count > _obstacleCenters.Length)
            {
                _obstacleCenters = new Vector2[count];
                _obstacleRadii = new float[count];
            }
            _obstacleCount = count;
            for (var i = 0; i < count; i++)
            {
                arena.GetObstacle(i, out var center, out var radius);
                _obstacleCenters[i] = new Vector2(center.x, center.z);
                _obstacleRadii[i] = Mathf.Max(0f, radius);
            }
            BucketObstacles();
        }

        private void BucketObstacles()
        {
            var cells = _obstacleFill.Length;
            System.Array.Clear(_obstacleStart, 0, _obstacleStart.Length);
            var total = 0;
            for (var i = 0; i < _obstacleCount; i++)
            {
                if (_obstacleRadii[i] <= 0f)
                {
                    continue;
                }
                ObstacleSpan(i, out var x0, out var x1, out var y0, out var y1);
                for (var y = y0; y <= y1; y++)
                {
                    for (var x = x0; x <= x1; x++)
                    {
                        _obstacleStart[y * _obstacleColumns + x + 1]++;
                        total++;
                    }
                }
            }
            for (var c = 0; c < cells; c++)
            {
                _obstacleStart[c + 1] += _obstacleStart[c];
                _obstacleFill[c] = _obstacleStart[c];
            }
            if (total > _obstacleItems.Length)
            {
                _obstacleItems = new int[Mathf.NextPowerOfTwo(total)];
            }
            for (var i = 0; i < _obstacleCount; i++)
            {
                if (_obstacleRadii[i] <= 0f)
                {
                    continue;
                }
                ObstacleSpan(i, out var x0, out var x1, out var y0, out var y1);
                for (var y = y0; y <= y1; y++)
                {
                    for (var x = x0; x <= x1; x++)
                    {
                        var cell = y * _obstacleColumns + x;
                        _obstacleItems[_obstacleFill[cell]] = i;
                        _obstacleFill[cell]++;
                    }
                }
            }
        }

        private void ObstacleSpan(int index, out int x0, out int x1, out int y0, out int y1)
        {
            var reach = _obstacleRadii[index] + MaxRadius + SteerMargin;
            var forward = reach + LookAhead;
            var influence = Mathf.Sqrt(forward * forward + reach * reach) + 0.1f;
            var center = _obstacleCenters[index] - _obstacleOrigin;
            x0 = Mathf.Clamp(Mathf.FloorToInt((center.x - influence) / ObstacleCell), 0, _obstacleColumns - 1);
            x1 = Mathf.Clamp(Mathf.FloorToInt((center.x + influence) / ObstacleCell), 0, _obstacleColumns - 1);
            y0 = Mathf.Clamp(Mathf.FloorToInt((center.y - influence) / ObstacleCell), 0, _obstacleRows - 1);
            y1 = Mathf.Clamp(Mathf.FloorToInt((center.y + influence) / ObstacleCell), 0, _obstacleRows - 1);
        }

        private int ObstacleCellOf(Vector2 point)
        {
            var x = Mathf.Clamp(Mathf.FloorToInt((point.x - _obstacleOrigin.x) / ObstacleCell), 0, _obstacleColumns - 1);
            var y = Mathf.Clamp(Mathf.FloorToInt((point.y - _obstacleOrigin.y) / ObstacleCell), 0, _obstacleRows - 1);
            return y * _obstacleColumns + x;
        }

        public void Prewarm(UnitKind kind, int count)
        {
            var pool = _pools[(int)kind];
            var parking = new Vector3(0f, -50f, 0f);
            for (var i = 0; i < count; i++)
            {
                var unit = Create(kind, parking);
                unit.Root.gameObject.SetActive(false);
                pool.Push(unit);
            }
        }

        public void QueuePrewarm(UnitKind kind, int count)
        {
            if (count <= 0 || _warmTail >= WarmSlots)
            {
                return;
            }
            _warmKinds[_warmTail] = kind;
            _warmCounts[_warmTail] = count;
            _warmTail++;
        }

        public void PrewarmStep(int budget)
        {
            while (budget > 0 && _warmHead < _warmTail)
            {
                var take = Mathf.Min(budget, _warmCounts[_warmHead]);
                Prewarm(_warmKinds[_warmHead], take);
                budget -= take;
                _warmCounts[_warmHead] -= take;
                if (_warmCounts[_warmHead] <= 0)
                {
                    _warmHead++;
                }
            }
        }

        public Unit Wrap(CardActor card)
        {
            var unit = new Unit();
            unit.Card = card;
            unit.Root = card.transform;
            unit.Kind = card.Kind;
            return unit;
        }

        public Unit Adopt(CardActor card, Transform root, UnitKind kind, UnitTuning tuning, Vector2 position)
        {
            var unit = new Unit();
            unit.Card = card;
            unit.Root = root;
            Init(unit, kind, Team.Order, tuning, position);
            Order.Add(unit);
            return unit;
        }

        public void Enlist(Unit unit, UnitKind kind, Team team, UnitTuning tuning, Vector2 position)
        {
            Init(unit, kind, team, tuning, position);
            if (team == Team.Order)
            {
                Order.Add(unit);
            }
            else
            {
                Horde.Add(unit);
            }
        }

        public Unit Spawn(UnitKind kind, Team team, UnitTuning tuning, Vector2 position)
        {
            position = Clamp(position);
            var world = new Vector3(position.x, 0f, position.y);
            var pool = _pools[(int)kind];
            Unit unit;
            if (pool.Count > 0)
            {
                unit = pool.Pop();
                unit.Root.position = world;
                unit.Root.gameObject.SetActive(true);
                unit.Card.ResetForReuse();
                if (unit.Card.IsLying)
                {
                    unit.Card.SetLying(false);
                }
            }
            else
            {
                unit = Create(kind, world);
            }
            Enlist(unit, kind, team, tuning, position);
            return unit;
        }

        public void Dismiss(Unit unit)
        {
            if (!unit.Alive)
            {
                return;
            }
            unit.Alive = false;
            unit.HashIndex = -1;
            if (unit.Team == Team.Order)
            {
                Order.Remove(unit);
            }
            else
            {
                var index = Horde.LastIndexOf(unit);
                if (index >= 0)
                {
                    var last = Horde.Count - 1;
                    Horde[index] = Horde[last];
                    Horde.RemoveAt(last);
                }
            }
            unit.Root.gameObject.SetActive(false);
            _pools[(int)unit.Kind].Push(unit);
        }

        public void DismissHordeAt(int index)
        {
            if (index < 0 || index >= Horde.Count)
            {
                return;
            }
            var unit = Horde[index];
            var last = Horde.Count - 1;
            Horde[index] = Horde[last];
            Horde.RemoveAt(last);
            if (!unit.Alive)
            {
                return;
            }
            unit.Alive = false;
            unit.HashIndex = -1;
            unit.Root.gameObject.SetActive(false);
            _pools[(int)unit.Kind].Push(unit);
        }

        public void Retire(Unit unit)
        {
            if (unit.Alive)
            {
                Dismiss(unit);
                return;
            }
            unit.HashIndex = -1;
            unit.Root.gameObject.SetActive(false);
            _pools[(int)unit.Kind].Push(unit);
        }

        public void Retune(Unit unit, UnitKind kind, UnitTuning tuning, CardActor card)
        {
            var share = unit.MaxHealth > 0f ? unit.Health / unit.MaxHealth : 1f;
            unit.Kind = kind;
            unit.Tuning = tuning;
            unit.Card = card;
            unit.MaxHealth = tuning.MaxHealth;
            unit.Health = Mathf.Max(1f, tuning.MaxHealth * share);
            unit.Radius = tuning.Radius;
            unit.Mass = tuning.Mass;
            unit.Speed = tuning.Speed;
            unit.ShownLift = -1f;
            unit.ShownFacing = Vector2.zero;
        }

        public void Rebuild()
        {
            Hash.Clear();
            var needed = Order.Count + Horde.Count;
            if (needed > _hashUnits.Length)
            {
                _hashUnits = new Unit[Mathf.NextPowerOfTwo(needed + 1)];
            }
            Insert(Order);
            Insert(Horde);
        }

        public void Sweep()
        {
            for (var i = Order.Count - 1; i >= 0; i--)
            {
                if (!Order[i].Alive)
                {
                    Order.RemoveAt(i);
                }
            }
            for (var i = Horde.Count - 1; i >= 0; i--)
            {
                if (Horde[i].Alive)
                {
                    continue;
                }
                var last = Horde.Count - 1;
                Horde[i] = Horde[last];
                Horde.RemoveAt(last);
            }
        }

        public void TickDying(float deltaTime)
        {
            for (var i = Dying.Count - 1; i >= 0; i--)
            {
                var unit = Dying[i];
                unit.DeathTimer -= deltaTime;
                if (unit.DeathTimer > 0f)
                {
                    continue;
                }
                unit.Root.gameObject.SetActive(false);
                _pools[(int)unit.Kind].Push(unit);
                var last = Dying.Count - 1;
                Dying[i] = Dying[last];
                Dying.RemoveAt(last);
            }
        }

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            _frame++;
            StepList(Order, deltaTime);
            StepList(Horde, deltaTime);
        }

        public Vector2 Detour(Vector2 from, Vector2 to)
        {
            var arena = _context.Arena;
            return arena != null ? arena.Detour(from, to) : to;
        }

        public float FootingAt(Vector2 position)
        {
            var arena = _context.Arena;
            if (arena == null)
            {
                return 1f;
            }
            var factor = arena.FootingAt(position);
            if (factor >= 0.999f)
            {
                return 1f;
            }
            var rust = _context.Rust;
            var presence = rust != null ? rust.RustAt(new Vector3(position.x, 0f, position.y)) : 1f;
            return FootingMath.Living(factor, presence);
        }

        public Unit Nearest(Vector2 position, float radius, Team team)
        {
            var filter = new TeamFilter { Units = _hashUnits, Team = team };
            var index = Hash.Nearest(position, radius, ref filter);
            return index >= 0 ? _hashUnits[index] : null;
        }

        public Unit NearestLeashed(Vector2 position, float radius, Team team, Vector2 leash, float leashRadius)
        {
            var filter = new TeamFilter { Units = _hashUnits, Team = team, Leash = leash, LeashSqr = leashRadius * leashRadius };
            var index = Hash.Nearest(position, radius, ref filter);
            return index >= 0 ? _hashUnits[index] : null;
        }

        public Unit NearestInFront(Vector2 position, Vector2 forward, float radius, float cosHalf, Team team)
        {
            var found = Hash.Query(position, radius, _aimHits);
            Unit best = null;
            var bestScore = float.MaxValue;
            for (var i = 0; i < found; i++)
            {
                var unit = _hashUnits[_aimHits[i]];
                if (unit == null || !unit.Alive || unit.Asleep || unit.Team != team)
                {
                    continue;
                }
                var score = AimMath.Score(unit.Position - position, forward, radius + unit.Radius, cosHalf);
                if (score >= 0f && score < bestScore)
                {
                    bestScore = score;
                    best = unit;
                }
            }
            return best;
        }

        public int CountAround(Vector2 center, float radius, Team team)
        {
            var found = Hash.Query(center, radius, _neighbors);
            var count = 0;
            for (var i = 0; i < found; i++)
            {
                var unit = _hashUnits[_neighbors[i]];
                if (unit != null && unit.Alive && !unit.Asleep && unit.Team == team)
                {
                    count++;
                }
            }
            return count;
        }

        public Vector2 Steer(Vector2 from, Vector2 direction, float radius)
        {
            var result = direction;
            var cell = ObstacleCellOf(from);
            var end = _obstacleStart[cell + 1];
            for (var k = _obstacleStart[cell]; k < end; k++)
            {
                var i = _obstacleItems[k];
                var toCenter = _obstacleCenters[i] - from;
                var reach = _obstacleRadii[i] + radius + SteerMargin;
                var ahead = Vector2.Dot(toCenter, direction);
                if (ahead <= 0f || ahead > reach + LookAhead)
                {
                    continue;
                }
                var lateral = toCenter - direction * ahead;
                var lateralDistance = lateral.magnitude;
                if (lateralDistance >= reach)
                {
                    continue;
                }
                var away = lateralDistance > 0.001f ? -lateral / lateralDistance : new Vector2(-direction.y, direction.x);
                var closeness = 1f - Mathf.Clamp01((ahead - reach * 0.5f) / (reach + LookAhead));
                result += away * ((1f - lateralDistance / reach) * closeness * 2.2f);
            }
            return result.sqrMagnitude > 0.0001f ? result.normalized : direction;
        }

        public Vector2 Clamp(Vector2 position)
        {
            position.x = Mathf.Clamp(position.x, _min.x, _max.x);
            position.y = Mathf.Clamp(position.y, _min.y, _max.y);
            return position;
        }

        public Vector2 ClampSide(Vector2 position, float sideZ, float radius)
        {
            position = Clamp(position);
            for (var w = 0; w < _wallZ.Length; w++)
            {
                if (!_wallClosed[w])
                {
                    continue;
                }
                var wall = _wallZ[w];
                var margin = WallHalfDepth + radius;
                if (sideZ <= wall)
                {
                    position.y = Mathf.Min(position.y, wall - margin);
                }
                else
                {
                    position.y = Mathf.Max(position.y, wall + margin);
                }
            }
            return position;
        }

        private Unit Create(UnitKind kind, Vector3 world)
        {
            var card = CardFactory.Create(kind, world, _parent, _context);
            var unit = new Unit();
            unit.Card = card;
            unit.Root = card.transform;
            unit.Kind = kind;
            return unit;
        }

        private void Init(Unit unit, UnitKind kind, Team team, UnitTuning tuning, Vector2 position)
        {
            unit.Kind = kind;
            unit.Team = team;
            unit.Tuning = tuning;
            unit.Position = position;
            unit.Home = position;
            unit.Facing = position.x > 0f ? Vector2.left : Vector2.right;
            unit.ShownFacing = Vector2.zero;
            unit.Move = Vector2.zero;
            unit.Knock = Vector2.zero;
            unit.AimPoint = position;
            unit.Heading = Vector2.zero;
            unit.Offset = Vector2.zero;
            unit.Lift = 0f;
            unit.LiftSpeed = 0f;
            unit.ShownLift = -1f;
            unit.MaxHealth = tuning.MaxHealth;
            unit.Health = tuning.MaxHealth;
            unit.Radius = tuning.Radius;
            unit.Mass = tuning.Mass;
            unit.Speed = tuning.Speed;
            unit.ThinkTimer = 0f;
            unit.AttackCooldown = 0f;
            unit.SkillCooldown = 0f;
            unit.ActionTime = 0f;
            unit.StunTimer = 0f;
            unit.HitHold = 0f;
            unit.FearTimer = 0f;
            unit.RustFactor = 0f;
            unit.Footing = 1f;
            unit.DeathTimer = 0f;
            unit.LastHurt = -100f;
            unit.WanderTimer = 0f;
            unit.BurnTimer = 0f;
            unit.Action = UnitAction.Idle;
            unit.Skill = 0;
            unit.SetTarget(null);
            unit.Id = _nextId++;
            unit.Phase = (unit.Id * 0.618034f) % 1f * Mathf.PI * 2f;
            unit.HashIndex = -1;
            unit.Slot = 0;
            unit.Region = WorldLayout.RegionAt(new Vector3(position.x, 0f, position.y));
            unit.Wave = 0;
            unit.Alive = true;
            unit.Quiet = false;
            unit.Ghost = false;
            unit.Invulnerable = false;
            unit.Arriving = false;
            unit.Returning = false;
            unit.Shattered = false;
            unit.Wander = false;
            unit.Herald = false;
            unit.Asleep = false;
            unit.AtWall = false;
            unit.Lantern = null;
        }

        private void Insert(List<Unit> units)
        {
            for (var i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (!unit.Alive)
                {
                    unit.HashIndex = -1;
                    continue;
                }
                var index = Hash.Insert(unit.Position);
                if (index >= _hashUnits.Length)
                {
                    System.Array.Resize(ref _hashUnits, _hashUnits.Length * 2);
                }
                _hashUnits[index] = unit;
                unit.HashIndex = index;
            }
        }

        private void StepList(List<Unit> units, float deltaTime)
        {
            for (var i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.Alive)
                {
                    if (((unit.Id + _frame) & 3) == 0)
                    {
                        unit.Footing = FootingAt(unit.Position);
                    }
                    StepUnit(unit, deltaTime);
                }
            }
        }

        private void StepUnit(Unit unit, float deltaTime)
        {
            if (unit.HitHold > 0f)
            {
                unit.HitHold -= deltaTime;
                unit.Card.SetMotion(Vector3.zero, unit.Tuning.Speed);
                return;
            }
            var knockSpeed = unit.Knock.magnitude;
            if (knockSpeed > 0.0001f)
            {
                var friction = unit.Airborne ? AirFriction : GroundFriction;
                var slowed = Mathf.Max(0f, knockSpeed - friction * deltaTime);
                unit.Knock *= slowed / knockSpeed;
            }
            var next = unit.Position + (unit.Move + unit.Knock) * deltaTime;
            if (!unit.Ghost && !unit.Airborne)
            {
                next += Separation(unit, next) * Mathf.Min(1f, SeparationRate * deltaTime);
            }
            next = PushOut(unit, next);
            next = Bound(unit, next);
            unit.Position = next;
            if (unit.Lift > 0f || unit.LiftSpeed > 0f)
            {
                Fly(unit, deltaTime);
            }
            unit.Root.position = new Vector3(next.x, 0f, next.y);
            unit.Card.SetMotion(new Vector3(unit.Move.x, 0f, unit.Move.y), unit.Tuning.Speed);
            if (Mathf.Abs(unit.Lift - unit.ShownLift) > 0.0005f)
            {
                unit.ShownLift = unit.Lift;
                unit.Card.SetLift(unit.Lift);
            }
            if (Vector2.Dot(unit.Facing, unit.ShownFacing) < FaceDot)
            {
                unit.ShownFacing = unit.Facing;
                unit.Card.Face(new Vector3(unit.Facing.x, 0f, unit.Facing.y));
            }
        }

        private void Fly(Unit unit, float deltaTime)
        {
            unit.LiftSpeed -= Gravity * deltaTime;
            unit.Lift += unit.LiftSpeed * deltaTime;
            if (unit.Lift > 0f)
            {
                return;
            }
            var impact = -unit.LiftSpeed;
            unit.Lift = 0f;
            unit.LiftSpeed = 0f;
            if (!unit.Quiet && impact > LandDustSpeed && _context.Vfx != null)
            {
                _context.Vfx.Play(VfxKind.Dust, unit.World, Vector3.up, Mathf.Clamp(impact * 0.09f, 0.5f, 1.6f) * (unit.Radius * 2.2f));
            }
            unit.Quiet = false;
        }

        private Vector2 Separation(Unit unit, Vector2 position)
        {
            var found = Hash.Query(position, unit.Radius + MaxRadius, _neighbors);
            var push = Vector2.zero;
            for (var i = 0; i < found; i++)
            {
                var index = _neighbors[i];
                var other = _hashUnits[index];
                if (other == unit || other == null || !other.Alive || other.Airborne || other.Ghost)
                {
                    continue;
                }
                var away = position - Hash.PositionOf(index);
                var want = unit.Radius + other.Radius;
                var sqr = away.sqrMagnitude;
                if (sqr >= want * want)
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                if (distance < 0.0001f)
                {
                    var angle = unit.Id * 2.39996f;
                    away = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
                else
                {
                    away /= distance;
                }
                var share = other.Mass / (unit.Mass + other.Mass);
                push += away * ((want - distance) * share);
            }
            return push;
        }

        private Vector2 PushOut(Unit unit, Vector2 position)
        {
            var cell = ObstacleCellOf(position);
            var end = _obstacleStart[cell + 1];
            for (var k = _obstacleStart[cell]; k < end; k++)
            {
                var i = _obstacleItems[k];
                var away = position - _obstacleCenters[i];
                var reach = _obstacleRadii[i] + unit.Radius;
                var sqr = away.sqrMagnitude;
                if (sqr >= reach * reach)
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                var normal = distance > 0.0001f ? away / distance : Vector2.right;
                position = _obstacleCenters[i] + normal * reach;
                var into = Vector2.Dot(unit.Knock, normal);
                if (into < 0f)
                {
                    unit.Knock -= normal * (into * 1.4f);
                }
            }
            return position;
        }

        private Vector2 Bound(Unit unit, Vector2 position)
        {
            if (position.x < _min.x || position.x > _max.x)
            {
                position.x = Mathf.Clamp(position.x, _min.x, _max.x);
                unit.Knock.x = 0f;
            }
            if (position.y < _min.y || position.y > _max.y)
            {
                position.y = Mathf.Clamp(position.y, _min.y, _max.y);
                unit.Knock.y = 0f;
            }
            unit.AtWall = false;
            var from = unit.Position.y;
            for (var w = 0; w < _wallZ.Length; w++)
            {
                if (!_wallClosed[w])
                {
                    continue;
                }
                var wall = _wallZ[w];
                var margin = WallHalfDepth + unit.Radius;
                if (from <= wall)
                {
                    if (position.y > wall - margin)
                    {
                        position.y = wall - margin;
                        unit.Knock.y = Mathf.Min(0f, unit.Knock.y);
                        unit.AtWall = true;
                    }
                }
                else if (position.y < wall + margin)
                {
                    position.y = wall + margin;
                    unit.Knock.y = Mathf.Max(0f, unit.Knock.y);
                    unit.AtWall = true;
                }
            }
            return position;
        }
    }
}
