using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class Population : MonoBehaviour
    {
        public const int Area = (int)(WorldLayout.Scale * WorldLayout.Scale);
        private const int MaxDormant = 32 * Area;
        private const int QueueSize = 8;
        private const int MaxTries = 240 * Area;
        private const int PendingSize = 32 * Area;

        [SerializeField] private int _wanderersMin = 20 * Area;
        [SerializeField] private int _wanderersMax = 25 * Area;
        [SerializeField] private int _clusterMin = 3;
        [SerializeField] private int _clusterMax = 5;
        [SerializeField] private float _clusterSpread = 2.8f;
        [SerializeField] private float _startClear = 11f;
        [SerializeField] private float _wakeClear = 16f;
        [SerializeField] private float _campClear = 3f;
        [SerializeField] private float _mouthClear = 3f;
        [SerializeField] private float _sideMargin = 3f;
        [SerializeField] private float _wallMargin = 2.5f;
        [SerializeField] private int _openingClusters = 2;
        [SerializeField] private float _openingNear = 11f;
        [SerializeField] private float _openingFar = 15f;
        [SerializeField] private float _openingSide = 10f;
        [SerializeField] private int _fallbackDormant = 10 * Area;
        [SerializeField] private float _riseRadius = 7f;
        [SerializeField] private int _riseGroup = 3;
        [SerializeField] private float _riseStagger = 0.22f;
        [SerializeField] private float _riseRest = 1.4f;
        [SerializeField] private float _riseSeconds = 1.1f;
        [SerializeField] private float _checkEvery = 0.15f;
        [SerializeField] private int _spawnPerFrame = 6;

        private readonly Unit[] _dormant = new Unit[WorldLayout.RegionCount * MaxDormant];
        private readonly int[] _dormantCount = new int[WorldLayout.RegionCount];
        private readonly bool[] _populated = new bool[WorldLayout.RegionCount];
        private readonly bool[] _laid = new bool[WorldLayout.RegionCount];
        private readonly bool[] _resting = new bool[WorldLayout.RegionCount];
        private readonly Unit[] _queue = new Unit[QueueSize];
        private readonly int[] _queueRegion = new int[QueueSize];
        private readonly float[] _queueAt = new float[QueueSize];
        private readonly Vector3[] _pending = new Vector3[PendingSize];
        private DemoContext _context;
        private Roster _roster;
        private HordeBrain _horde;
        private Combat _combat;
        private SeededRandom _random;
        private Transform _parent;
        private Vector2 _start;
        private Vector2 _clear;
        private float _clearRadius;
        private int _queued;
        private int _pendingCount;
        private float _clock;
        private float _checkTimer;
        private float _nextGroupAt;

        public void Setup(DemoContext context, Roster roster, HordeBrain horde, Combat combat, SeededRandom random, Transform parent, Vector2 start)
        {
            _context = context;
            _roster = roster;
            _horde = horde;
            _combat = combat;
            _random = random;
            _parent = parent;
            _start = start;
            _clear = start;
            _clearRadius = _startClear;
        }

        public int WanderersMax => _wanderersMax;

        public int Pending => _pendingCount;

        public int DormantCount(int region)
        {
            return region >= 0 && region < WorldLayout.RegionCount ? _dormantCount[region] : 0;
        }

        public bool IsPopulated(int region)
        {
            return region < 0 || region >= WorldLayout.RegionCount || _populated[region] || _resting[region];
        }

        public int Populate(int region, bool opening)
        {
            if (IsPopulated(region))
            {
                return 0;
            }
            _populated[region] = true;
            var placed = Wanderers(region, opening, false);
            LayDead(region);
            return placed;
        }

        public void Wake(int awakeMin, int awakeMax, Vector2 commander)
        {
            for (var region = Mathf.Max(0, awakeMin); region <= awakeMax && region < WorldLayout.RegionCount; region++)
            {
                if (IsPopulated(region))
                {
                    continue;
                }
                _populated[region] = true;
                _clear = commander;
                _clearRadius = _wakeClear;
                Wanderers(region, false, true);
                LayDead(region);
            }
        }

        public void LayDead(int region)
        {
            if (region < 0 || region >= WorldLayout.RegionCount || _laid[region] || _resting[region])
            {
                return;
            }
            _laid[region] = true;
            PlaceDormant(region);
        }

        public void Rest(int region)
        {
            if (region < 0 || region >= WorldLayout.RegionCount)
            {
                return;
            }
            _resting[region] = true;
            for (var i = _queued - 1; i >= 0; i--)
            {
                if (_queueRegion[i] != region)
                {
                    continue;
                }
                var unit = _queue[i];
                _combat.Effect(VfxKind.Embers, unit.World, Vector3.up, 0.7f);
                _roster.Retire(unit);
                RemoveQueued(i);
            }
            for (var i = _pendingCount - 1; i >= 0; i--)
            {
                if ((int)_pending[i].z == region)
                {
                    _pending[i] = _pending[_pendingCount - 1];
                    _pendingCount--;
                }
            }
        }

        public void LayToRest(int region, Vector2 origin, float radius, bool effects)
        {
            if (region < 0 || region >= WorldLayout.RegionCount)
            {
                return;
            }
            var offset = region * MaxDormant;
            var radiusSqr = radius * radius;
            for (var i = _dormantCount[region] - 1; i >= 0; i--)
            {
                var unit = _dormant[offset + i];
                if ((unit.Position - origin).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                if (effects)
                {
                    _combat.Effect(VfxKind.Embers, unit.World, Vector3.up, 0.7f);
                }
                _roster.Retire(unit);
                var last = offset + _dormantCount[region] - 1;
                _dormant[offset + i] = _dormant[last];
                _dormant[last] = null;
                _dormantCount[region]--;
            }
        }

        public int Tick(float deltaTime, Unit commander, bool commanderDown, int awakeMin, int awakeMax, int room)
        {
            if (deltaTime <= 0f)
            {
                return 0;
            }
            _clock += deltaTime;
            var raised = SpawnPending();
            for (var i = _queued - 1; i >= 0; i--)
            {
                if (_clock < _queueAt[i] || room <= 0)
                {
                    continue;
                }
                Raise(_queue[i], _queueRegion[i], commander);
                RemoveQueued(i);
                raised++;
                room--;
            }
            _checkTimer -= deltaTime;
            if (_checkTimer > 0f)
            {
                return raised;
            }
            _checkTimer = _checkEvery;
            if (commanderDown || _clock < _nextGroupAt || room <= 0)
            {
                return raised;
            }
            var region = WorldLayout.RegionAt(commander.World);
            if (_resting[region] || region < awakeMin || region > awakeMax)
            {
                return raised;
            }
            var picked = 0;
            for (var g = 0; g < _riseGroup && room > 0 && _queued < QueueSize; g++)
            {
                var best = Closest(region, commander.Position);
                if (best < 0)
                {
                    break;
                }
                var slot = region * MaxDormant + best;
                Enqueue(_dormant[slot], region, _clock + g * _riseStagger);
                var last = region * MaxDormant + _dormantCount[region] - 1;
                _dormant[slot] = _dormant[last];
                _dormant[last] = null;
                _dormantCount[region]--;
                picked++;
                room--;
            }
            if (picked > 0)
            {
                _nextGroupAt = _clock + _riseRest;
            }
            return raised;
        }

        private int Wanderers(int region, bool opening, bool gradual)
        {
            var wanted = _random.Range(_wanderersMin, _wanderersMax + 1);
            var placed = 0;
            var clusters = 0;
            for (var tries = 0; tries < MaxTries && placed < wanted; tries++)
            {
                var center = opening && clusters < _openingClusters ? OpeningPoint(clusters) : RandomPoint(region);
                if (!Valid(center, region))
                {
                    continue;
                }
                clusters++;
                var size = Mathf.Min(wanted - placed, _random.Range(_clusterMin, _clusterMax + 1));
                for (var k = 0; k < size; k++)
                {
                    var point = center + _random.InsideUnitCircle() * _clusterSpread;
                    var at = Valid(point, region) ? point : center;
                    if (gradual && _pendingCount < PendingSize)
                    {
                        _pending[_pendingCount++] = new Vector3(at.x, at.y, region);
                    }
                    else
                    {
                        _horde.SpawnWanderer(UnitKind.Faminto, at, region);
                    }
                }
                placed += size;
            }
            return placed;
        }

        private int SpawnPending()
        {
            var spawned = 0;
            while (_pendingCount > 0 && spawned < _spawnPerFrame)
            {
                var next = _pending[--_pendingCount];
                _horde.SpawnWanderer(UnitKind.Faminto, new Vector2(next.x, next.y), (int)next.z);
                spawned++;
            }
            return spawned;
        }

        private int Closest(int region, Vector2 position)
        {
            var best = -1;
            var bestSqr = _riseRadius * _riseRadius;
            var offset = region * MaxDormant;
            for (var i = 0; i < _dormantCount[region]; i++)
            {
                var sqr = (_dormant[offset + i].Position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        private void Enqueue(Unit unit, int region, float at)
        {
            _queue[_queued] = unit;
            _queueRegion[_queued] = region;
            _queueAt[_queued] = at;
            _queued++;
        }

        private void RemoveQueued(int index)
        {
            var last = _queued - 1;
            _queue[index] = _queue[last];
            _queueRegion[index] = _queueRegion[last];
            _queueAt[index] = _queueAt[last];
            _queue[last] = null;
            _queued = last;
        }

        private void Raise(Unit unit, int region, Unit commander)
        {
            _horde.Raise(unit, unit.Position, region, commander.Position, _riseSeconds);
            _combat.Sound(SfxKind.Rise, unit.World, 0.8f, 0.12f);
        }

        private void PlaceDormant(int region)
        {
            var arena = _context.Arena;
            var authored = arena != null ? Mathf.Min(arena.DormantDeadCount(region), MaxDormant) : 0;
            for (var i = 0; i < authored; i++)
            {
                var point = arena.DormantDead(region, i);
                AddDormant(region, new Vector2(point.x, point.z));
            }
            var wanted = authored > 0 ? Mathf.Min(authored * Area, MaxDormant) : _fallbackDormant;
            var placed = authored;
            for (var tries = 0; tries < MaxTries && placed < wanted; tries++)
            {
                var point = RandomPoint(region);
                if (!Valid(point, region) || (arena != null && arena.Blocked(new Vector3(point.x, 0f, point.y), 0.6f)))
                {
                    continue;
                }
                AddDormant(region, point);
                placed++;
            }
        }

        private void AddDormant(int region, Vector2 point)
        {
            if (_dormantCount[region] >= MaxDormant)
            {
                return;
            }
            var card = CardFactory.Create(UnitKind.Faminto, new Vector3(point.x, 0f, point.y), _parent, _context);
            card.Face(_random.Value() < 0.5f ? Vector3.left : Vector3.right);
            card.SetLying(true);
            var unit = _roster.Wrap(card);
            unit.Position = point;
            unit.Region = region;
            _dormant[region * MaxDormant + _dormantCount[region]] = unit;
            _dormantCount[region]++;
        }

        private Vector2 OpeningPoint(int index)
        {
            var side = (index & 1) == 0 ? -1f : 1f;
            return new Vector2(side * _random.Range(3f, _openingSide), _start.y + _random.Range(_openingNear, _openingFar));
        }

        private Vector2 RandomPoint(int region)
        {
            var half = WorldLayout.HalfWidth - _sideMargin;
            var minZ = WorldLayout.RegionMinZ(region) + _wallMargin;
            var maxZ = WorldLayout.RegionMaxZ(region) - _wallMargin;
            return new Vector2(_random.Range(-half, half), _random.Range(minZ, maxZ));
        }

        private bool Valid(Vector2 point, int region)
        {
            var half = WorldLayout.HalfWidth - _sideMargin;
            if (point.x < -half || point.x > half)
            {
                return false;
            }
            if (point.y < WorldLayout.RegionMinZ(region) + _wallMargin || point.y > WorldLayout.RegionMaxZ(region) - _wallMargin)
            {
                return false;
            }
            var camp = WorldLayout.Camp;
            var campClear = WorldLayout.CampRadius + _campClear;
            if ((point - new Vector2(camp.x, camp.z)).sqrMagnitude < campClear * campClear)
            {
                return false;
            }
            var mouth = WorldLayout.MouthPosition(region);
            var mouthClear = WorldLayout.MouthRadius(region) + _mouthClear;
            if ((point - new Vector2(mouth.x, mouth.z)).sqrMagnitude < mouthClear * mouthClear)
            {
                return false;
            }
            return (point - _start).sqrMagnitude >= _startClear * _startClear && (point - _clear).sqrMagnitude >= _clearRadius * _clearRadius;
        }
    }
}
