using UnityEngine;

namespace TechDemo
{
    public sealed class Arena : MonoBehaviour
    {
        [SerializeField] private int _seed = 1207;
        [SerializeField] private Vector3 _playerSpawn = new Vector3(0f, 0f, -2f);
        [SerializeField] private Vector3 _campPosition = new Vector3(0f, 0f, -6f);
        [SerializeField] private Vector3 _mouthA = new Vector3(-14f, 0f, 14f);
        [SerializeField] private Vector3 _mouthB = new Vector3(16f, 0f, 10f);
        [SerializeField] private float _mouthRadius = 4f;
        [SerializeField] private float _cameraPitch = 40f;
        [SerializeField] private float _propRespawnSeconds = 35f;
        [SerializeField] private float _chunkSettleSeconds = 5f;
        [SerializeField] private float _chunkSinkSeconds = 2.2f;
        [SerializeField] private float _crateBreakDamage = 50f;
        [SerializeField] private float _barrelBreakDamage = 70f;
        [SerializeField] private float _shatterForce = 9f;
        [SerializeField] private float _lanternWind = 1.2f;
        [SerializeField] private float _brazierIntensity = 10f;
        [SerializeField] private float _brazierRange = 10f;
        [SerializeField] private float _towerIntensity = 42f;
        [SerializeField] private float _towerRange = 26f;
        [SerializeField] private float _lanternIntensity = 5f;
        [SerializeField] private float _lanternRange = 7f;
        [SerializeField] private float _mouthIntensity = 13f;
        [SerializeField] private float _mouthRange = 12f;

        private ArenaKit _kit;
        private ObstacleSet _obstacles;
        private PropYard _yard;
        private RustMouth[] _mouths = new RustMouth[0];
        private float _night;
        private int _turn;
        private bool _deepNight;
        private bool _built;

        public Vector3 PlayerSpawn => _playerSpawn;

        public Vector3 CampPosition => _campPosition;

        public int MouthCount => _mouths.Length;

        public int ObstacleCount => _obstacles != null ? _obstacles.Count : 0;

        public float MouthRadius => _mouthRadius;

        public int PropCount => _yard != null ? _yard.Count : 0;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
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
                box.center = new Vector3(0f, -0.5f, 0f);
                box.size = new Vector3(200f, 1f, 200f);
            }
            _yard = new PropYard(_kit, _propRespawnSeconds, _chunkSettleSeconds, _chunkSinkSeconds, _crateBreakDamage, _barrelBreakDamage, _shatterForce);
            BackdropBuilder.Build(_kit);
            AbbeyBuilder.Build(_kit);
            EdgeBuilder.Build(_kit);
            CampBuilder.Build(_kit, _yard, _campPosition);
            _mouths = new RustMouth[2];
            _mouths[0] = RustMouth.Create(_kit, "Mouth West", _mouthA, _mouthRadius, _seed + 11);
            _mouths[1] = RustMouth.Create(_kit, "Mouth East", _mouthB, _mouthRadius, _seed + 23);
            if (context.Rust != null)
            {
                for (var i = 0; i < _mouths.Length; i++)
                {
                    context.Rust.AddMouth(_mouths[i].Center, _mouthRadius);
                }
            }
            PlaceProps();
            StaticBatchingUtility.Combine(staticRoot.gameObject);
            _built = true;
        }

        public Vector3 MouthPosition(int index)
        {
            return ValidMouth(index) ? _mouths[index].Center : Vector3.zero;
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
            _yard.Tick(deltaTime);
            if (_kit.Bell != null)
            {
                _kit.Bell.Tick(deltaTime);
            }
            if (_kit.Banner != null)
            {
                _kit.Banner.Tick(time);
            }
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
                lanterns[i].Push(time, _lanternWind);
            }
        }

        private bool ValidMouth(int index)
        {
            return index >= 0 && index < _mouths.Length && _mouths[index] != null;
        }

        private void PlaceProps()
        {
            var camp = _campPosition;
            _yard.AddCrate(camp + new Vector3(-8.4f, 0f, -4.6f), 8f, 2);
            _yard.AddCrate(camp + new Vector3(-8.35f, 1.12f, -4.55f), 31f, 0);
            _yard.AddCrate(camp + new Vector3(-9.7f, 0f, -3.8f), -14f, 1);
            _yard.AddBarrel(camp + new Vector3(-7.1f, 0f, -5.4f), 0f, false);
            _yard.AddBarrel(camp + new Vector3(-9.3f, 0f, -5.8f), 40f, true);
            _yard.AddCrate(camp + new Vector3(6f, 0f, -4.8f), 25f, 1);
            _yard.AddCrate(camp + new Vector3(7.2f, 0f, -5.5f), -8f, 0);
            _yard.AddBarrel(camp + new Vector3(4.95f, 0f, -5.65f), 0f, false);
            _yard.AddBarrel(camp + new Vector3(6.6f, 0f, -3.55f), 0f, false);
            _yard.AddBarrel(camp + new Vector3(7.9f, 0f, -4.3f), 110f, true);
            _yard.AddCrate(camp + new Vector3(6.8f, 0f, 3.4f), 33f, 1);
            _yard.AddBarrel(camp + new Vector3(7.75f, 0f, 2.55f), 0f, false);
            _yard.AddCrate(new Vector3(-11.6f, 0f, 28.2f), 6f, 2);
            _yard.AddCrate(new Vector3(-12.95f, 0f, 27.5f), -20f, 0);
            _yard.AddBarrel(new Vector3(-11f, 0f, 27.15f), 0f, false);
            _yard.AddCrate(new Vector3(7.6f, 0f, 29.4f), 12f, 1);
            _yard.AddBarrel(new Vector3(8.8f, 0f, 29.9f), 0f, false);
            _yard.AddBarrel(new Vector3(6.45f, 0f, 29.75f), 0f, false);
            _yard.AddCrate(new Vector3(-27.8f, 0f, -3.5f), 18f, 1);
            _yard.AddCrate(new Vector3(-27.1f, 0f, -2.3f), -9f, 0);
            _yard.AddCrate(new Vector3(27.2f, 0f, -6f), 4f, 2);
            _yard.AddBarrel(new Vector3(26.1f, 0f, -6.9f), 0f, false);
        }

        public bool IsWallOpen(int wall)
        {
            return false;
        }

        public void OpenWall(int wall)
        {
        }

        public void SetRegionCleansed(int region)
        {
        }

        public int SurvivorSpawnCount(int region)
        {
            return 0;
        }

        public UnityEngine.Vector3 SurvivorSpawn(int region, int index)
        {
            return WorldLayout.MouthPosition(region);
        }

        public int DormantDeadCount(int region)
        {
            return 0;
        }

        public UnityEngine.Vector3 DormantDead(int region, int index)
        {
            return WorldLayout.RegionCenter(region);
        }
    }
}
