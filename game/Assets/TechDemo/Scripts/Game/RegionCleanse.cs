using UnityEngine;

namespace TechDemo
{
    internal sealed class RegionCleanse : MonoBehaviour
    {
        [SerializeField] private float _waveSeconds = 5f;
        [SerializeField] private float _waveLinger = 0.3f;
        [SerializeField] private int _killsPerFrame = 6;
        [SerializeField] private float _revealSeconds = 3f;
        [SerializeField] private float _slowScale = 0.25f;
        [SerializeField] private float _slowSeconds = 1f;
        [SerializeField] private float _trauma = 0.8f;
        [SerializeField] private float _collapseRadius = 7f;
        [SerializeField] private float _collapseDamage = 80f;
        [SerializeField] private float _shockwaveForce = 14f;
        [SerializeField] private float _wallTrauma = 0.25f;
        [SerializeField] private int _survivorBase = 3;
        [SerializeField] private int _survivorMax = 5;
        [SerializeField] private float _survivorDelay = 0.8f;
        [SerializeField] private float _survivorStagger = 0.4f;
        [SerializeField] private float _lastSurvivorsAt = 4.5f;
        [SerializeField] private float _survivorJitter = 1.2f;
        [SerializeField] private float _survivorSide = 6f;
        [SerializeField] private float _beaconPad = 0.8f;
        [SerializeField] private float _campBeaconRadius = 2.4f;
        [SerializeField] private CystWallTuning _wallTuning = new CystWallTuning();

        private readonly bool[] _cleansed = new bool[WorldLayout.RegionCount];
        private readonly bool[] _active = new bool[WorldLayout.RegionCount];
        private readonly float[] _elapsed = new float[WorldLayout.RegionCount];
        private readonly float[] _radius = new float[WorldLayout.RegionCount];
        private readonly float[] _survivorsAt = new float[WorldLayout.RegionCount];
        private readonly int[] _survivorsDue = new int[WorldLayout.RegionCount];
        private readonly int[] _survivorsOut = new int[WorldLayout.RegionCount];
        private readonly bool[] _wallOpen = new bool[WorldLayout.WallCount];
        private readonly bool[] _wallPassable = new bool[WorldLayout.WallCount];
        private DemoContext _context;
        private Roster _roster;
        private Combat _combat;
        private ArmyBrain _army;
        private Population _population;
        private GameHud _hud;
        private CystWalls _walls;
        private bool _announced;

        public int Count { get; private set; }

        internal CystWalls Walls => _walls;

        public bool Busy { get; private set; }

        public bool Killing { get; private set; }

        public Vector2 Beacon { get; private set; }

        public float BeaconRadius { get; private set; }

        public void Setup(DemoContext context, Roster roster, Combat combat, ArmyBrain army, Population population, GameHud hud)
        {
            _context = context;
            _roster = roster;
            _combat = combat;
            _army = army;
            _population = population;
            _hud = hud;
            _walls = new CystWalls(_wallTuning, context, combat, GetComponent<HordeBrain>(), hud);
            Beacon = new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z);
            BeaconRadius = _campBeaconRadius;
        }

        public bool IsCleansed(int region)
        {
            return region >= 0 && region < WorldLayout.RegionCount && _cleansed[region];
        }

        public bool IsWallOpen(int wall)
        {
            return wall >= 0 && wall < WorldLayout.WallCount && _wallOpen[wall];
        }

        public bool Connected(int a, int b)
        {
            var low = Mathf.Min(a, b);
            var high = Mathf.Max(a, b);
            for (var w = low; w < high; w++)
            {
                if (!IsWallOpen(w))
                {
                    return false;
                }
            }
            return true;
        }

        public bool Begin(int region)
        {
            if (!Claim(region))
            {
                return false;
            }
            var mouth = WorldLayout.MouthPosition(region);
            var mouthRadius = WorldLayout.MouthRadius(region);
            var arena = _context.Arena;
            if (arena != null)
            {
                arena.SetMouthHealth(region, 0f);
                arena.CloseMouth(region);
                arena.Shockwave(mouth, mouthRadius + 4f, _shockwaveForce);
            }
            _combat.Effect(VfxKind.MouthCollapse, mouth, Vector3.up, mouthRadius / 3.4f);
            if (_context.HitStop != null)
            {
                _context.HitStop.SlowMotion(_slowScale, _slowSeconds);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(_trauma);
            }
            _combat.Sound(SfxKind.Bell, mouth, 1f, 0.2f);
            _combat.Sound(SfxKind.Break, mouth, 1f, 0.2f);
            BurnAround(new Vector2(mouth.x, mouth.z), mouthRadius);
            var radius = RustField.CleanseReach(region, mouth);
            _radius[region] = radius;
            if (_context.Rust != null)
            {
                _context.Rust.CleanseRegion(region, mouth, _waveSeconds);
            }
            if (_context.Vfx != null)
            {
                _context.Vfx.CleanseWave(mouth, radius, _waveSeconds);
                _context.Vfx.SetRegionMurk(region, 0f);
            }
            _combat.Sound(SfxKind.Cleanse, mouth, 1f, 0.2f);
            var daylight = Daylight();
            if (_context.Lighting != null)
            {
                _context.Lighting.LightRegion(region);
                _context.Lighting.SetDaylight(daylight);
            }
            if (_context.Audio != null)
            {
                _context.Audio.SetDaylight(daylight);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.Reveal(WorldLayout.RegionCenter(region), _revealSeconds);
            }
            if (arena != null)
            {
                arena.SetRegionCleansed(region);
            }
            _roster.CacheObstacles();
            _population.Rest(region);
            _active[region] = true;
            _elapsed[region] = 0f;
            _survivorsDue[region] = Mathf.Min(_survivorBase + region, _survivorMax);
            _survivorsOut[region] = 0;
            _survivorsAt[region] = Mathf.Max(_lastSurvivorsAt, _waveSeconds * 0.5f + _survivorDelay);
            Busy = true;
            _hud.Banner(GameText.Cleansed(region), true);
            return true;
        }

        public bool Instant(int region, Vector2 commander)
        {
            if (!Claim(region))
            {
                return false;
            }
            var mouth = WorldLayout.MouthPosition(region);
            var arena = _context.Arena;
            if (arena != null)
            {
                arena.SetMouthHealth(region, 0f);
                arena.CloseMouth(region);
            }
            if (_context.Rust != null)
            {
                _context.Rust.CleanseRegion(region, mouth, 0f);
            }
            if (_context.Vfx != null)
            {
                _context.Vfx.SetRegionMurk(region, 0f);
            }
            var daylight = Daylight();
            if (_context.Lighting != null)
            {
                _context.Lighting.LightRegion(region);
                _context.Lighting.SetDaylight(daylight);
            }
            if (_context.Audio != null)
            {
                _context.Audio.SetDaylight(daylight);
            }
            if (arena != null)
            {
                arena.SetRegionCleansed(region);
            }
            if (region < WorldLayout.WallCount)
            {
                _walls.Open(region);
                _wallOpen[region] = true;
                Pass(region);
                if (arena != null)
                {
                    arena.OpenWall(region);
                }
            }
            _roster.CacheObstacles();
            _population.Rest(region);
            _population.LayToRest(region, new Vector2(mouth.x, mouth.z), RustField.CleanseReach(region, mouth), false);
            Dismiss(region);
            var due = Mathf.Min(_survivorBase + region, _survivorMax);
            for (var k = 0; k < due; k++)
            {
                var angle = (k + region * 2.3f) * 2.39996f;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (2.4f + 0.3f * k);
                var position = _roster.ClampSide(commander + offset - Vector2.up * 2f, commander.y, 0.4f);
                _army.Recruit(Survivor(k), position, false);
            }
            if (Count >= WorldLayout.RegionCount)
            {
                _announced = true;
            }
            return true;
        }

        public void Tick(float deltaTime, Unit commander)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            TickWalls(deltaTime, commander);
            if (!Busy)
            {
                return;
            }
            var busy = false;
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                if (!_active[r])
                {
                    continue;
                }
                _elapsed[r] += deltaTime;
                var t = _elapsed[r];
                if (t <= _waveSeconds + _waveLinger)
                {
                    Sweep(r, t);
                }
                if (r < WorldLayout.WallCount && t > _waveSeconds + _waveLinger)
                {
                    _walls.Wake(r);
                }
                while (_survivorsOut[r] < _survivorsDue[r] && t >= _survivorsAt[r] + _survivorsOut[r] * _survivorStagger)
                {
                    Release(r, _survivorsOut[r], commander);
                    _survivorsOut[r]++;
                }
                if (t > _waveSeconds + _waveLinger && _survivorsOut[r] >= _survivorsDue[r])
                {
                    _active[r] = false;
                    Finish(commander);
                    continue;
                }
                busy = true;
            }
            Busy = busy;
        }

        private bool Claim(int region)
        {
            if (region < 0 || region >= WorldLayout.RegionCount || _cleansed[region])
            {
                return false;
            }
            _cleansed[region] = true;
            Count++;
            Beacon = new Vector2(WorldLayout.MouthPosition(region).x, WorldLayout.MouthPosition(region).z);
            BeaconRadius = WorldLayout.MouthRadius(region) + _beaconPad;
            return true;
        }

        private float Daylight()
        {
            return (float)Count / WorldLayout.RegionCount;
        }

        private void Finish(Unit commander)
        {
            if (_announced || Count < WorldLayout.RegionCount)
            {
                return;
            }
            _announced = true;
            _hud.Banner(GameText.ValleyClean, true);
            _combat.Sound(SfxKind.Bell, commander.World, 0.9f, 0.3f);
        }

        private void Sweep(int region, float time)
        {
            var front = RustField.CleanseFront(_radius[region], _waveSeconds, time);
            var frontSqr = front * front;
            var mouth = WorldLayout.MouthPosition(region);
            var origin = new Vector2(mouth.x, mouth.z);
            var minZ = WorldLayout.RegionMinZ(region);
            var maxZ = WorldLayout.RegionMaxZ(region);
            _population.LayToRest(region, origin, front, true);
            var horde = _roster.Horde;
            var kills = 0;
            Killing = true;
            for (var i = horde.Count - 1; i >= 0 && kills < _killsPerFrame; i--)
            {
                var unit = horde[i];
                if (!unit.Alive || unit.Team != Team.Rust)
                {
                    continue;
                }
                var position = unit.Position;
                if (position.y < minZ || position.y > maxZ)
                {
                    continue;
                }
                var offset = position - origin;
                var sqr = offset.sqrMagnitude;
                if (sqr > frontSqr)
                {
                    continue;
                }
                var distance = Mathf.Sqrt(sqr);
                var direction = distance > 0.01f ? offset / distance : Vector2.up;
                _combat.Effect(VfxKind.Embers, unit.Chest, Vector3.up, 0.6f);
                _combat.Kill(unit, direction, 3f);
                kills++;
            }
            Killing = false;
        }

        private void BurnAround(Vector2 center, float mouthRadius)
        {
            var horde = _roster.Horde;
            var radius = _collapseRadius + mouthRadius * 0.5f;
            var radiusSqr = radius * radius;
            for (var i = 0; i < horde.Count; i++)
            {
                var unit = horde[i];
                if (!unit.Alive || unit.Asleep)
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
                var falloff = 1f - 0.5f * distance / radius;
                _combat.Strike(unit, null, _collapseDamage * falloff, direction, 12f * falloff, 7f * falloff, 0.6f, false);
            }
        }

        private void Pass(int wall)
        {
            _wallPassable[wall] = true;
            _roster.SetWallClosed(wall, false);
        }

        private void TickWalls(float deltaTime, Unit commander)
        {
            _walls.Tick(deltaTime, commander);
            for (var w = 0; w < WorldLayout.WallCount; w++)
            {
                if (!_wallOpen[w] && _walls.IsBroken(w))
                {
                    OpenWall(w);
                }
                if (_wallOpen[w] && !_wallPassable[w] && _walls.SinceBroken(w) >= _wallTuning.PassDelay)
                {
                    Pass(w);
                }
            }
        }

        private void OpenWall(int wall)
        {
            _wallOpen[wall] = true;
            var arena = _context.Arena;
            if (arena != null)
            {
                arena.OpenWall(wall);
            }
            if (_context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(_wallTrauma);
            }
            _hud.Banner(GameText.WallBroken[Mathf.Clamp(wall, 0, GameText.WallBroken.Length - 1)], false);
        }

        private void Release(int region, int index, Unit commander)
        {
            var position = SurvivorPoint(region, index);
            var commanderRegion = WorldLayout.RegionAt(commander.World);
            if (!Connected(region, commanderRegion))
            {
                var angle = index * 2.39996f;
                position = commander.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 5f;
            }
            position = _roster.ClampSide(position, position.y, 0.4f);
            var unit = _army.Recruit(Survivor(index), position, true);
            _combat.Effect(VfxKind.Dust, unit.World, Vector3.up, 1f);
            if (index == 0)
            {
                _hud.Banner(GameText.Survivors, false);
            }
        }

        private Vector2 SurvivorPoint(int region, int index)
        {
            var arena = _context.Arena;
            var count = arena != null ? arena.SurvivorSpawnCount(region) : 0;
            if (count > 0)
            {
                var point = arena.SurvivorSpawn(region, index % count);
                var flat = new Vector2(point.x, point.z);
                if (index >= count)
                {
                    var angle = index * 2.39996f;
                    flat += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _survivorJitter;
                }
                return flat;
            }
            var side = (index & 1) == 0 ? -1f : 1f;
            var x = side * (WorldLayout.Width * 0.5f - _survivorSide);
            var z = WorldLayout.RegionCenter(region).z + (index - 2) * 3f;
            return new Vector2(x, z);
        }

        private static UnitKind Survivor(int index)
        {
            return (index & 1) == 0 ? UnitKind.Aldeao : UnitKind.Aldea;
        }

        private void Dismiss(int region)
        {
            var minZ = WorldLayout.RegionMinZ(region);
            var maxZ = WorldLayout.RegionMaxZ(region);
            var horde = _roster.Horde;
            for (var i = horde.Count - 1; i >= 0; i--)
            {
                var unit = horde[i];
                if (unit.Alive && unit.Position.y >= minZ && unit.Position.y <= maxZ)
                {
                    _roster.DismissHordeAt(i);
                }
            }
        }
    }
}
