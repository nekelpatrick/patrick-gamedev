using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class Population : MonoBehaviour
    {
        private const int MaxDormant = 32;
        private const int QueueSize = 8;
        private const int MaxTries = 240;

        [SerializeField] private int _wanderersMin = 20;
        [SerializeField] private int _wanderersMax = 25;
        [SerializeField] private int _clusterMin = 3;
        [SerializeField] private int _clusterMax = 5;
        [SerializeField] private float _clusterSpread = 2.8f;
        [SerializeField] private float _startClear = 11f;
        [SerializeField] private float _campClear = 3f;
        [SerializeField] private float _mouthClear = 3f;
        [SerializeField] private float _sideMargin = 3f;
        [SerializeField] private float _wallMargin = 2.5f;
        [SerializeField] private int _openingClusters = 2;
        [SerializeField] private float _openingNear = 11f;
        [SerializeField] private float _openingFar = 15f;
        [SerializeField] private float _openingSide = 10f;
        [SerializeField] private int _fallbackDormant = 10;
        [SerializeField] private float _riseRadius = 7f;
        [SerializeField] private int _riseGroup = 3;
        [SerializeField] private float _riseStagger = 0.22f;
        [SerializeField] private float _riseRest = 1.4f;
        [SerializeField] private float _riseSeconds = 1.1f;
        [SerializeField] private float _checkEvery = 0.15f;

        private readonly Unit[] _dormant = new Unit[WorldLayout.RegionCount * MaxDormant];
        private readonly int[] _dormantCount = new int[WorldLayout.RegionCount];
        private readonly bool[] _populated = new bool[WorldLayout.RegionCount];
        private readonly bool[] _resting = new bool[WorldLayout.RegionCount];
        private readonly Unit[] _queue = new Unit[QueueSize];
        private readonly int[] _queueRegion = new int[QueueSize];
        private readonly float[] _queueAt = new float[QueueSize];
        private DemoContext _context;
        private Roster _roster;
        private HordeBrain _horde;
        private Combat _combat;
        private SeededRandom _random;
        private Transform _parent;
        private Vector2 _start;
        private int _queued;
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
        }

        public int WanderersMax => _wanderersMax;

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
                    _horde.SpawnWanderer(UnitKind.Faminto, Valid(point, region) ? point : center, region);
                }
                placed += size;
            }
            PlaceDormant(region);
            return placed;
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
            var raised = 0;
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
            var count = arena != null ? Mathf.Min(arena.DormantDeadCount(region), MaxDormant) : 0;
            if (count > 0)
            {
                for (var i = 0; i < count; i++)
                {
                    var point = arena.DormantDead(region, i);
                    AddDormant(region, new Vector2(point.x, point.z));
                }
                return;
            }
            var placed = 0;
            for (var tries = 0; tries < MaxTries && placed < _fallbackDormant; tries++)
            {
                var point = RandomPoint(region);
                if (!Valid(point, region))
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
            var half = WorldLayout.Width * 0.5f - _sideMargin;
            var minZ = WorldLayout.RegionMinZ(region) + _wallMargin;
            var maxZ = WorldLayout.RegionMaxZ(region) - _wallMargin;
            return new Vector2(_random.Range(-half, half), _random.Range(minZ, maxZ));
        }

        private bool Valid(Vector2 point, int region)
        {
            var half = WorldLayout.Width * 0.5f - _sideMargin;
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
            return (point - _start).sqrMagnitude >= _startClear * _startClear;
        }
    }
}
