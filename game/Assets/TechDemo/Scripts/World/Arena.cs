using PatrickGamedev.Core.Rendering;
using UnityEngine;

namespace TechDemo
{
    public sealed class Arena : MonoBehaviour
    {
        [SerializeField] private int _seed = 1207;
        [SerializeField] private float _cameraPitch = 40f;
        [SerializeField] private float _propRespawnSeconds = 35f;
        [SerializeField] private float _chunkSettleSeconds = 5f;
        [SerializeField] private float _chunkSinkSeconds = 2.2f;
        [SerializeField] private float _crateBreakDamage = 50f;
        [SerializeField] private float _barrelBreakDamage = 70f;
        [SerializeField] private float _shatterForce = 9f;
        [SerializeField] private float _lanternWind = 1.2f;
        [SerializeField] private float _windReach = 34f;
        [SerializeField] private float _brazierIntensity = 10f;
        [SerializeField] private float _brazierRange = 10f;
        [SerializeField] private float _towerIntensity = 42f;
        [SerializeField] private float _towerRange = 26f;
        [SerializeField] private float _lanternIntensity = 5f;
        [SerializeField] private float _lanternRange = 7f;
        [SerializeField] private float _mouthIntensity = 6f;
        [SerializeField] private float _mouthRange = 9.5f;
        [SerializeField] private int _rustChunks = 72;
        [SerializeField] private float _rustChunkSettleSeconds = 4f;
        [SerializeField] private float _rustChunkSinkSeconds = 2.4f;
        [SerializeField] private float _wallRoadHalfWidth = 22f * WorldLayout.Scale;
        [SerializeField] private float _wallLightIntensity = 2.4f;
        [SerializeField] private float _wallLightRange = 3f;
        [SerializeField] private float _cleanseWaveSeconds = 5f;
        [SerializeField] private float _cleanseWaveMargin = 2f;
        [SerializeField] private float _beaconDelay = 1.1f;
        [SerializeField] private float _propFadeRadius = 2.6f;
        [SerializeField] private float _propFadeHeight = 1.1f;
        [SerializeField] private float _propFadeKeep = 0.2f;
        [SerializeField] private float _propFadeInner = 0.55f;
        [SerializeField] private float _propFadeMargin = 0.7f;
        [SerializeField] private float _matFooting = 1f;
        [SerializeField] private float _thicketFooting = 0.65f;
        [SerializeField] private float _tarFooting = 0.5f;
        [SerializeField] private float _rootCrumbleSeconds = 3f;
        [SerializeField] private float _rootBurnSeconds = 22f;

        private readonly float[] _beaconAt = new float[WorldLayout.RegionCount];
        private DemoContext _context;
        private Transform _commander;
        private readonly bool[] _cleansed = new bool[WorldLayout.RegionCount];
        private ArenaKit _kit;
        private CameraRig _rig;
        private ObstacleSet _obstacles;
        private PropYard _yard;
        private RustMouth[] _mouths = new RustMouth[0];
        private CystWall[] _walls = new CystWall[0];
        private Beacon[] _beacons = new Beacon[0];
        private AldeiaDusk _dusk;
        private GraveField[] _graves = new GraveField[0];
        private RootField _roots;
        private float _night;
        private int _turn;
        private bool _deepNight;
        private bool _built;
        private bool _ticked;

        public Vector3 PlayerSpawn => WorldLayout.PlayerSpawn;

        public Vector3 CampPosition => WorldLayout.Camp;

        public int MouthCount => _mouths.Length;

        public int ObstacleCount => _obstacles != null ? _obstacles.Count : 0;

        public float MouthRadius => WorldLayout.MouthRadius(0);

        public int PropCount => _yard != null ? _yard.Count : 0;

#if UNITY_INCLUDE_TESTS
        public PropYard Yard => _yard;
#endif

        public Material GlowMaterial => _kit != null && _kit.Materials != null ? _kit.Materials.FxGlow : null;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _context = context;
            _rig = context.CameraRig;
            var staticRoot = new GameObject("Static").transform;
            staticRoot.SetParent(transform, false);
            var dynamicRoot = new GameObject("Dynamic").transform;
            dynamicRoot.SetParent(transform, false);
            _obstacles = new ObstacleSet(context.PlayArea);
            _kit = new ArenaKit(context, ArenaMaterials.Load(), staticRoot, dynamicRoot, _obstacles, _seed, _cameraPitch);
            _kit.BrazierIntensity = _brazierIntensity;
            _kit.BrazierRange = _brazierRange;
            _kit.TowerIntensity = _towerIntensity;
            _kit.TowerRange = _towerRange;
            _kit.LanternIntensity = _lanternIntensity;
            _kit.LanternRange = _lanternRange;
            _kit.MouthIntensity = _mouthIntensity;
            _kit.MouthRange = _mouthRange;
            if (context.Rust == null)
            {
                var floor = new GameObject("Floor Collider");
                floor.transform.SetParent(staticRoot, false);
                var box = floor.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -0.5f, WorldLayout.PlayArea.center.z);
                box.size = new Vector3(WorldLayout.Width + 136f, 1f, WorldLayout.PlayArea.size.z + 120f);
            }
            _yard = new PropYard(_kit, _propRespawnSeconds, _chunkSettleSeconds, _chunkSinkSeconds, _crateBreakDamage, _barrelBreakDamage, _shatterForce);
            _kit.Chunks = new RustChunks(_kit, _rustChunks, _rustChunkSettleSeconds, _rustChunkSinkSeconds);
            BackdropBuilder.Build(_kit);
            EdgeBuilder.Build(_kit);
            CampBuilder.Build(_kit, _yard, WorldLayout.Camp);
            PlaceCampProps(WorldLayout.Camp);
            _mouths = new RustMouth[WorldLayout.RegionCount];
            for (var i = 0; i < _mouths.Length; i++)
            {
                _mouths[i] = RustMouth.Create(_kit, "Mouth " + WorldLayout.RegionName(i), WorldLayout.MouthPosition(i), WorldLayout.MouthRadius(i), _seed + 11 + i * 12);
            }
            _walls = new CystWall[WorldLayout.WallCount];
            for (var w = 0; w < _walls.Length; w++)
            {
                _walls[w] = CystWall.Create(_kit, w, _wallRoadHalfWidth, _wallLightIntensity, _wallLightRange);
            }
            AbbeyBuilder.Build(_kit);
            RegionDressing.Build(_kit, _yard);
            BlightGrowth.Build(_kit);
            _dusk = AldeiaDusk.Build(_kit);
            _beacons = new Beacon[WorldLayout.RegionCount];
            for (var i = 0; i < _beacons.Length; i++)
            {
                var mouth = WorldLayout.MouthPosition(i);
                var foot = mouth + new Vector3(0f, 0f, -(WorldLayout.MouthRadius(i) * 1.12f + 0.8f));
                _beacons[i] = Beacon.Create(_kit, foot, _seed + 400 + i * 7);
                _beaconAt[i] = -1f;
            }
            _kit.Decals.Build(_kit);
            _graves = new GraveField[WorldLayout.RegionCount];
            for (var i = 0; i < _graves.Length; i++)
            {
                _graves[i] = GraveField.Build(_kit, i);
            }
            _roots = RootField.Build(_kit, RootField.Survey(_kit), _rootCrumbleSeconds, _rootBurnSeconds);
            _kit.Points.Settle(_obstacles);
            StaticBatchingUtility.Combine(staticRoot.gameObject);
            _kit.OwnBatchedMeshes(staticRoot);
            _built = true;
        }

        public int FadedMaterials => _kit != null && _kit.Materials != null ? _kit.Materials.FadedCount : 0;

        internal RootField Roots => _roots;

        public Vector2 Detour(Vector2 from, Vector2 to)
        {
            return _roots != null && _roots.Detour(from, to, out var via) ? via : to;
        }

        public float FootingAt(Vector2 position)
        {
            return _roots != null ? _roots.FootingFactor(position, _matFooting, _thicketFooting, _tarFooting) : 1f;
        }

        private void OnDestroy()
        {
            OccluderFade.Clear();
            RootField.Reset();
            _roots = null;
            if (_kit != null)
            {
                _kit.Release();
                _kit = null;
            }
            _built = false;
        }

        public Vector3 MouthPosition(int index)
        {
            return ValidMouth(index) ? WorldLayout.MouthPosition(index) : Vector3.zero;
        }

        public bool IsMouthOpen(int index)
        {
            return ValidMouth(index) && _mouths[index].IsOpen;
        }

        public void SetMouthHealth(int index, float health01)
        {
            if (ValidMouth(index))
            {
                _mouths[index].SetHealth(health01);
            }
        }

        public void HitMouth(int index, float strength)
        {
            if (ValidMouth(index))
            {
                _mouths[index].Hit(strength);
            }
        }

        public void CloseMouth(int index)
        {
            if (!ValidMouth(index))
            {
                return;
            }
            if (_mouths[index].Close())
            {
                RingBell(0.8f);
            }
        }

        public void OpenMouth(int index)
        {
            if (ValidMouth(index))
            {
                _mouths[index].Open();
            }
        }

        public bool IsWallOpen(int wall)
        {
            return wall >= 0 && wall < _walls.Length && _walls[wall].IsOpen;
        }

        public void OpenWall(int wall)
        {
            if (wall < 0 || wall >= _walls.Length || _walls[wall].IsOpen)
            {
                return;
            }
            _walls[wall].Open();
        }

        public void WakeWall(int wall)
        {
            if (ValidWall(wall))
            {
                _walls[wall].Wake();
            }
        }

        public void PulseWall(int wall)
        {
            if (ValidWall(wall))
            {
                _walls[wall].Pulse();
            }
        }

        public void SetWallSwell(int wall, float swell01)
        {
            if (ValidWall(wall))
            {
                _walls[wall].SetSwell(swell01);
            }
        }

        public void FlinchWall(int wall, int cyst, float strength)
        {
            if (ValidWall(wall))
            {
                _walls[wall].Flinch(cyst, strength);
            }
        }

        private bool ValidWall(int wall)
        {
            return wall >= 0 && wall < _walls.Length && _walls[wall] != null;
        }

        public void SetRegionCleansed(int region)
        {
            if (!_built || region < 0 || region >= WorldLayout.RegionCount || _cleansed[region])
            {
                return;
            }
            _cleansed[region] = true;
            var mouth = WorldLayout.MouthPosition(region);
            var speed = WaveRadius(region) / Mathf.Max(0.1f, _cleanseWaveSeconds);
            var clusters = _kit.Clusters;
            for (var i = 0; i < clusters.Count; i++)
            {
                var cluster = clusters[i];
                if (cluster.Crumbled || WorldLayout.RegionAt(cluster.Center) != region)
                {
                    continue;
                }
                var offset = cluster.Center - mouth;
                offset.y = 0f;
                cluster.Crumble(offset.magnitude / speed);
            }
            if (_roots != null)
            {
                _roots.Cleanse(region, Time.time, speed, !_ticked);
            }
            _beaconAt[region] = _beaconDelay;
            _graves[region].Begin(RustField.CleanseReach(region, mouth), _cleanseWaveSeconds, !_ticked);
        }

        public int GraveCount(int region)
        {
            return ValidGraves(region) ? _graves[region].Count : 0;
        }

        public int GravesRaised(int region)
        {
            return ValidGraves(region) ? _graves[region].Raised : 0;
        }

        public bool GravesShown(int region)
        {
            return ValidGraves(region) && _graves[region].Visible;
        }

        public int HeapCount(int region)
        {
            return ValidGraves(region) ? _graves[region].HeapCount : 0;
        }

        public float HeapBuried(int region, int heap)
        {
            return ValidGraves(region) && heap >= 0 && heap < _graves[region].HeapCount ? _graves[region].HeapBuried(heap) : 0f;
        }

        public int SurvivorSpawnCount(int region)
        {
            return _built ? _kit.Points.SurvivorCount(region) : 0;
        }

        public Vector3 SurvivorSpawn(int region, int index)
        {
            return _built ? _kit.Points.Survivor(region, index) : WorldLayout.RegionCenter(region);
        }

        public int DormantDeadCount(int region)
        {
            return _built ? _kit.Points.DormantCount(region) : 0;
        }

        public Vector3 DormantDead(int region, int index)
        {
            return _built ? _kit.Points.Dormant(region, index) : WorldLayout.RegionCenter(region);
        }

        public bool Blocked(Vector3 point, float margin)
        {
            return _obstacles != null && _obstacles.Blocked(point, margin);
        }

        public void GetObstacle(int index, out Vector3 center, out float radius)
        {
            if (_obstacles == null)
            {
                center = Vector3.zero;
                radius = 0f;
                return;
            }
            _obstacles.Get(index, out center, out radius);
        }

        public void Shockwave(Vector3 center, float radius, float force)
        {
            if (!_built || radius <= 0f || force <= 0f)
            {
                return;
            }
            _yard.Shockwave(center, radius, force);
            _kit.Chunks.Shockwave(center, radius, force);
            var lanterns = _kit.Lanterns;
            for (var i = 0; i < lanterns.Count; i++)
            {
                lanterns[i].Shockwave(center, radius, force);
            }
            for (var i = 0; i < _mouths.Length; i++)
            {
                _mouths[i].Shockwave(center, radius, force);
            }
            var bell = _kit.Bell;
            if (bell != null)
            {
                var offset = bell.Position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude < radius * radius)
                {
                    bell.Ring(force / 12f);
                }
            }
        }

        public void SetNight(float t)
        {
            var night = Mathf.Clamp01(t);
            var change = night - _night;
            _night = night;
            if (!_built)
            {
                return;
            }
            if (night > 0.85f)
            {
                _deepNight = true;
            }
            else if (_deepNight && night < 0.1f)
            {
                _deepNight = false;
                _yard.RestoreAll();
            }
            if (Mathf.Abs(change) < 0.0002f)
            {
                return;
            }
            var turn = change > 0f ? 1 : -1;
            if (turn != _turn)
            {
                _turn = turn;
                RingBell(1f);
            }
        }

        public void RingBell(float strength)
        {
            if (_built && _kit.Bell != null)
            {
                _kit.Bell.Ring(strength);
            }
        }

        public void RestoreProps()
        {
            if (_built)
            {
                _yard.RestoreAll();
            }
        }

        private void Update()
        {
            if (!_built)
            {
                return;
            }
            var deltaTime = Time.deltaTime;
            var time = Time.time;
            var fires = _kit.Fires;
            for (var i = 0; i < fires.Count; i++)
            {
                fires[i].Tick(time, _night);
            }
            var lanterns = _kit.Lanterns;
            for (var i = 0; i < lanterns.Count; i++)
            {
                lanterns[i].Tick(time, _night);
            }
            for (var i = 0; i < _mouths.Length; i++)
            {
                _mouths[i].Tick(deltaTime, time, _night);
            }
            var masses = _kit.Masses;
            for (var i = 0; i < masses.Count; i++)
            {
                masses[i].Tick(deltaTime);
            }
            for (var w = 0; w < _walls.Length; w++)
            {
                _walls[w].Tick(deltaTime);
            }
            _dusk.Tick(deltaTime, _cleansed[AldeiaGloom.Region]);
            for (var i = 0; i < _beacons.Length; i++)
            {
                if (_beaconAt[i] >= 0f)
                {
                    _beaconAt[i] -= deltaTime;
                    if (_beaconAt[i] < 0f)
                    {
                        _beacons[i].Light();
                    }
                }
                _beacons[i].Tick(deltaTime, time, _night, NearFocus(_beacons[i].Position));
            }
            _kit.Chunks.Tick(deltaTime);
            _yard.Tick(deltaTime);
            if (_kit.Bell != null)
            {
                _kit.Bell.Tick(deltaTime);
            }
            if (_kit.Banner != null)
            {
                _kit.Banner.Tick(time, NearFocus(_kit.Banner.Position));
            }
            for (var i = 0; i < _graves.Length; i++)
            {
                _graves[i].Tick(deltaTime);
            }
            _ticked = true;
        }

        private void LateUpdate()
        {
            if (!_built)
            {
                return;
            }
            if (_commander == null && _context != null && _context.Game != null)
            {
                _commander = _context.Game.Commander;
            }
            if (_commander == null)
            {
                OccluderFade.Clear();
                return;
            }
            OccluderFade.Feed(_commander.position + Vector3.up * _propFadeHeight, new OccluderFadeCone(_propFadeRadius, _propFadeKeep, _propFadeInner, _propFadeMargin));
        }

        private void FixedUpdate()
        {
            if (!_built)
            {
                return;
            }
            var time = Time.time;
            var lanterns = _kit.Lanterns;
            for (var i = 0; i < lanterns.Count; i++)
            {
                if (NearFocus(lanterns[i].LampPosition))
                {
                    lanterns[i].Push(time, _lanternWind);
                }
            }
        }

        private bool NearFocus(Vector3 position)
        {
            if (_rig == null)
            {
                return true;
            }
            var offset = position - _rig.FocusPoint;
            offset.y = 0f;
            return offset.sqrMagnitude < _windReach * _windReach;
        }

        private bool ValidGraves(int region)
        {
            return region >= 0 && region < _graves.Length && _graves[region] != null;
        }

        private bool ValidMouth(int index)
        {
            return index >= 0 && index < _mouths.Length && _mouths[index] != null;
        }

        private float WaveRadius(int region)
        {
            var mouth = WorldLayout.MouthPosition(region);
            var half = WorldLayout.Width * 0.5f;
            var dx = Mathf.Max(Mathf.Abs(-half - mouth.x), Mathf.Abs(half - mouth.x));
            var dz = Mathf.Max(Mathf.Abs(WorldLayout.RegionMinZ(region) - mouth.z), Mathf.Abs(WorldLayout.RegionMaxZ(region) - mouth.z));
            return Mathf.Sqrt(dx * dx + dz * dz) + _cleanseWaveMargin;
        }

        private void PlaceCampProps(Vector3 camp)
        {
            _yard.AddCrate(camp + new Vector3(-7.6f, 0f, -4.9f), 8f, 2);
            _yard.AddCrate(camp + new Vector3(-7.55f, 1.12f, -4.85f), 31f, 0);
            _yard.AddCrate(camp + new Vector3(-8.7f, 0f, -3.7f), -14f, 1);
            _yard.AddBarrel(camp + new Vector3(-6.7f, 0f, -6.6f), 0f, false);
            _yard.AddBarrel(camp + new Vector3(-8.6f, 0f, -6.2f), 40f, true);
            _yard.AddCrate(camp + new Vector3(7.5f, 0f, -5f), 25f, 1);
            _yard.AddCrate(camp + new Vector3(8.5f, 0f, -6.1f), -8f, 0);
            _yard.AddBarrel(camp + new Vector3(7f, 0f, -6.8f), 0f, false);
            _yard.AddBarrel(camp + new Vector3(8.7f, 0f, -4f), 110f, true);
            _yard.AddCrate(camp + new Vector3(7.2f, 0f, 3.9f), 33f, 1);
            _yard.AddBarrel(camp + new Vector3(8.1f, 0f, 3f), 0f, false);
        }
    }
}
