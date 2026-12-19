using System;
using System.Collections;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class VfxLibrary : MonoBehaviour
    {
        private const int KindCount = (int)VfxKind.BoneDust + 1;
        private const float LiftBelow = 0.15f;
        private const float HitHeight = 0.9f;

        private static readonly VfxKind[] PoolOrder =
        {
            VfxKind.HitSpark, VfxKind.DeathBurst, VfxKind.Dust, VfxKind.RustFlakes, VfxKind.Slash, VfxKind.ClawSlash, VfxKind.Embers, VfxKind.GoldSparks,
            VfxKind.Blood, VfxKind.RiseDust, VfxKind.BoneDust, VfxKind.BoltTrail, VfxKind.SlagSplash, VfxKind.LevelUp, VfxKind.CleanseRing, VfxKind.MouthCollapse, VfxKind.WolfTransform
        };

        private static readonly VfxKind[] NightOrder = { VfxKind.HitSpark, VfxKind.DeathBurst };

        internal static readonly Color ClawInner = FxPalette.Rot;
        internal static readonly Color ClawCore = FxPalette.Bone;
        internal static readonly Color ClawEdge = FxPalette.RotDark;

        [SerializeField] private int _seed = 1337;
        [SerializeField] private bool _ambientEnabled = true;
        [SerializeField] private bool _deferPools = true;
        [SerializeField] private float _slashSeconds = 0.13f;
        [SerializeField] private float _slashIntensity = 1.4f;
        [SerializeField] private float _clawSeconds = 0.16f;
        [SerializeField] private float _clawIntensity = 2.4f;
        [SerializeField] private float _clawStagger = 0.025f;
        [SerializeField] private float _columnSeconds = 0.45f;
        [SerializeField] private float _columnHeight = 0.55f;
        [SerializeField] private float _columnIntensity = 0.85f;
        [SerializeField] private float _levelUpGap = 1.2f;
        [SerializeField] private float _levelUpLight = 1.3f;
        [SerializeField] private float _nightBlendSeconds = 4f;
        [SerializeField] private float _calmInSeconds = 0.35f;
        [SerializeField] private float _calmOutSeconds = 1.6f;
        [SerializeField] private int _flashLights = 8;
        [SerializeField] private int _burnLights = 6;
        [SerializeField] private float _maxRingScale = 2.6f;
        [SerializeField] private float _ringFlash = 2f;
        [SerializeField] private float _ringFlashSeconds = 0.35f;
        [SerializeField] private float _collapseBurn = 3.2f;
        [SerializeField] private float _collapseBurnSeconds = 1.6f;
        [SerializeField] private float _crumbleFlashScale = 1.2f;
        [SerializeField] private bool _murkEnabled = true;
        [SerializeField] private int _murkBodyCount = 90;
        [SerializeField] private int _murkBankCount = 44;
        [SerializeField] private float _murkBodyAlpha = 0.4f;
        [SerializeField] private float _murkBankAlpha = 0.55f;
        [SerializeField] private float _murkDissolveSeconds = 4f;
        [SerializeField] private float _murkClearInner = 3f;
        [SerializeField] private float _murkClearOuter = 13f;
        [SerializeField] private float _murkClearFloor = 0.35f;
        [SerializeField] private float _murkFogBlend = 0.35f;
        [SerializeField] private float _murkNightDim = 0.45f;
        [SerializeField] private float _hushRadius = 8f;
        [SerializeField] private float _hushFadeSeconds = 0.6f;

        private readonly FxPool[] _pools = new FxPool[KindCount];
        private readonly FxPool[] _nightPools = new FxPool[KindCount];
        private readonly float[] _murkTargets = { 1f, 1f, 1f };
        private DemoContext _context;
        private FxMaterials _materials;
        private FxMeshSlots _slashes;
        private FxMeshSlots _claws;
        private FxMeshSlots _columns;
        private FxLights _flashes;
        private FxLights _burns;
        private FxGoldStream _goldStream;
        private FxAmbient _ambient;
        private FxMurk _murk;
        private FxCleanseWave _wave;
        private FxCrumble _crumble;
        private SeededRandom _random;
        private Transform _ground;
        private float _night;
        private float _calm;
        private float _levelUpReadyAt;
        private bool _flip;
        private bool _built;

        public float CleanseRingRadius => FxRecipes.CleanseRadius;

        public float LevelUpColumnHeight => _columnHeight * 1.15f;

        public float LevelUpColumnSeconds => _columnSeconds;

        public void Build(DemoContext context)
        {
            if (_built)
            {
                return;
            }

            _context = context;
            _random = new SeededRandom(_seed);
            _materials = new FxMaterials();
            _ground = new GameObject("Fx Ground Plane").transform;
            _ground.SetParent(transform, false);
            _ground.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            try
            {
                BuildMeshes();
                _flashes = new FxLights(transform, _flashLights);
                _burns = new FxLights(transform, _burnLights);
                _goldStream = new FxGoldStream(transform, _materials, _random);
                _wave = new FxCleanseWave(transform, _materials, _ground, _random);
                _crumble = new FxCrumble(transform, _materials, _ground, _random);
                if (_murkEnabled)
                {
                    _murk = new FxMurk(transform, _materials, _random, _murkBodyCount, _murkBankCount, _murkBodyAlpha, _murkBankAlpha, _murkDissolveSeconds, _murkClearInner, _murkClearOuter, _murkClearFloor, _murkFogBlend, _murkNightDim);
                }

                if (_ambientEnabled)
                {
                    _ambient = new FxAmbient(transform, _materials, _random, _murk);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            _night = -1f;
            _built = true;
            if (_deferPools)
            {
                StartCoroutine(BuildPools());
                return;
            }

            for (var i = 0; i < PoolOrder.Length; i++)
            {
                BuildPool(PoolOrder[i]);
            }

            for (var i = 0; i < NightOrder.Length; i++)
            {
                BuildNightPool(NightOrder[i]);
            }
        }

        public void Play(VfxKind kind, Vector3 position, Vector3 direction, float scale)
        {
            if (!_built)
            {
                return;
            }

            switch (kind)
            {
                case VfxKind.Slash:
                    Slash(position, direction, scale);
                    return;
                case VfxKind.ClawSlash:
                    Claw(position, direction, scale);
                    return;
                case VfxKind.LevelUp:
                    LevelUp(position, scale);
                    return;
                case VfxKind.ThornCrumble:
                    Crumble(position, direction, scale);
                    return;
                case VfxKind.CleanseRing:
                    scale = Mathf.Min(scale, _maxRingScale);
                    break;
            }

            var index = (int)kind;
            if (index < 0 || index >= _pools.Length)
            {
                return;
            }

            var night = NightNow();
            var pool = night && _nightPools[index] != null ? _nightPools[index] : _pools[index];
            if (pool == null)
            {
                return;
            }

            pool.Play(position, direction, scale);
            Light(kind, position, scale, night);
        }

        public void Deflect(Vector3 position, Vector3 direction, float scale)
        {
            var pool = _built ? _nightPools[(int)VfxKind.HitSpark] : null;
            if (pool != null)
            {
                pool.Play(position, direction, scale);
            }
        }

        public void GoldStream(Vector3 from, Transform target, int count, Action<int> arrived)
        {
            if (_built && _goldStream != null)
            {
                _goldStream.Launch(from, target, count, arrived);
                return;
            }

            if (arrived == null)
            {
                return;
            }

            for (var i = 0; i < count; i++)
            {
                arrived(1);
            }
        }

        public void CleanseWave(Vector3 origin, float maxRadius, float seconds)
        {
            if (!_built || _wave == null)
            {
                return;
            }

            _wave.Launch(origin, maxRadius, seconds);
        }

        public void SetRegionMurk(int region, float amount)
        {
            if (region < 0 || region >= _murkTargets.Length)
            {
                return;
            }

            _murkTargets[region] = Mathf.Clamp01(amount);
            if (amount > 0f && _wave != null)
            {
                _wave.Forget(region);
            }

            if (_murk != null)
            {
                _murk.SetTarget(region, amount);
            }
        }

        internal float HushLeft => _ambient != null ? _ambient.HushLeft : 0f;

        internal float HushRadius => _hushRadius;

        internal int AmbientEmbersNear(Vector3 center, float radius, byte minAlpha)
        {
            return _ambient != null ? _ambient.Embers(center, radius, minAlpha) : 0;
        }

        public void Hush(Vector3 center, float seconds)
        {
            if (_built && _ambient != null)
            {
                _ambient.Hush(center, _hushRadius, seconds, _hushFadeSeconds);
            }
        }

        public float RegionMurk(int region)
        {
            if (region < 0 || region >= _murkTargets.Length)
            {
                return 0f;
            }

            return _murk != null ? _murk.Amount(region) : _murkTargets[region];
        }

        private void LateUpdate()
        {
            if (!_built)
            {
                return;
            }

            var deltaTime = Time.deltaTime;
            if (_slashes != null)
            {
                _slashes.Tick(deltaTime);
            }

            if (_claws != null)
            {
                _claws.Tick(deltaTime);
            }

            if (_columns != null)
            {
                _columns.Tick(deltaTime);
            }

            if (_flashes != null)
            {
                _flashes.Tick(deltaTime);
                _burns.Tick(deltaTime);
            }

            if (_goldStream != null)
            {
                _goldStream.Tick(deltaTime);
            }

            var rig = _context != null ? _context.CameraRig : null;
            var focus = rig != null ? rig.FocusPoint : WorldLayout.PlayerSpawn;
            var game = _context != null ? _context.Game : null;
            var nightTarget = game != null && game.IsNight ? 1f : 0f;
            _night = _night < 0f ? nightTarget : Mathf.MoveTowards(_night, nightTarget, Time.unscaledDeltaTime / Mathf.Max(0.1f, _nightBlendSeconds));
            if (_wave != null)
            {
                _wave.Tick(deltaTime, focus, _context != null ? _context.Rust : null);
                var burning = _wave.Burning;
                _calm = Mathf.MoveTowards(_calm, burning ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.05f, burning ? _calmInSeconds : _calmOutSeconds));
                if (_context != null && _context.Lighting != null)
                {
                    _context.Lighting.SetLensCalm(_calm);
                }
            }

            if (_murk != null)
            {
                _murk.Tick(focus, deltaTime, Time.unscaledDeltaTime, _night, RenderSettings.fogColor, _wave);
            }

            if (_ambient != null)
            {
                _ambient.Tick(focus, _night, deltaTime, _murk);
            }

            if (_crumble != null)
            {
                _crumble.Tick(deltaTime);
            }
        }

        private void OnDestroy()
        {
            if (_materials != null)
            {
                _materials.Release();
                _materials = null;
            }

            _built = false;
        }

        private IEnumerator BuildPools()
        {
            for (var i = 0; i < PoolOrder.Length; i++)
            {
                BuildPool(PoolOrder[i]);
                yield return null;
            }

            for (var i = 0; i < NightOrder.Length; i++)
            {
                BuildNightPool(NightOrder[i]);
                yield return null;
            }
        }

        private bool NightNow()
        {
            var game = _context != null ? _context.Game : null;
            return game != null && game.IsNight;
        }

        private void BuildPool(VfxKind kind)
        {
            if (_pools[(int)kind] != null || _materials == null)
            {
                return;
            }

            try
            {
                _pools[(int)kind] = Recipe(kind, false);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void BuildNightPool(VfxKind kind)
        {
            if (_nightPools[(int)kind] != null || _materials == null || !HitTones.HasNightVariant(kind))
            {
                return;
            }

            try
            {
                _nightPools[(int)kind] = Recipe(kind, true);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private FxPool Recipe(VfxKind kind, bool night)
        {
            switch (kind)
            {
                case VfxKind.HitSpark:
                    return FxRecipes.HitSpark(transform, _materials, _ground, _random, night);
                case VfxKind.Blood:
                    return FxRecipes.Blood(transform, _materials, _ground, _random);
                case VfxKind.RustFlakes:
                    return FxRecipes.RustFlakes(transform, _materials, _ground, _random);
                case VfxKind.Dust:
                    return FxRecipes.Dust(transform, _materials, _ground, _random);
                case VfxKind.Slash:
                    return FxRecipes.SlashMotes(transform, _materials, _random);
                case VfxKind.ClawSlash:
                    return FxRecipes.ClawBits(transform, _materials, _random);
                case VfxKind.DeathBurst:
                    return FxRecipes.DeathBurst(transform, _materials, _ground, _random, night);
                case VfxKind.GoldSparks:
                    return FxRecipes.GoldSparks(transform, _materials, _random);
                case VfxKind.LevelUp:
                    return FxRecipes.LevelUp(transform, _materials, _random);
                case VfxKind.CleanseRing:
                    return FxRecipes.CleanseRing(transform, _materials, _random);
                case VfxKind.WolfTransform:
                    return FxRecipes.WolfTransform(transform, _materials, _random);
                case VfxKind.BoltTrail:
                    return FxRecipes.BoltTrail(transform, _materials, _random);
                case VfxKind.SlagSplash:
                    return FxRecipes.SlagSplash(transform, _materials, _ground, _random);
                case VfxKind.Embers:
                    return FxRecipes.Embers(transform, _materials, _random);
                case VfxKind.MouthCollapse:
                    return FxRecipes.MouthCollapse(transform, _materials, _ground, _random);
                case VfxKind.RiseDust:
                    return FxRecipes.RiseDust(transform, _materials, _ground, _random);
                case VfxKind.BoneDust:
                    return FxRecipes.BoneDust(transform, _materials, _ground, _random);
                default:
                    return null;
            }
        }

        private void BuildMeshes()
        {
            var slashMesh = FxMeshes.Crescent("Slash", 28, 140f, 2f, 0.42f, new Vector3(0f, 0f, -1.06f), new Color(0.55f, 0.45f, 0.3f), FxPalette.WarmWhite, FxPalette.Gold);
            var clawMesh = FxMeshes.Crescent("Claw", 24, 120f, 2f, 0.16f, new Vector3(0f, 0f, -1.1f), ClawInner, ClawCore, ClawEdge);
            var columnMesh = FxMeshes.Column("Column", 24);
            _materials.Own(slashMesh);
            _materials.Own(clawMesh);
            _materials.Own(columnMesh);
            var slashMaterial = _materials.Get(FxMaterialKind.Slash);
            var columnMaterial = _materials.Get(FxMaterialKind.Column);
            if (columnMaterial != null && columnMaterial.mainTexture != null)
            {
                columnMaterial.mainTexture.wrapMode = TextureWrapMode.Repeat;
            }

            if (slashMaterial != null)
            {
                _slashes = new FxMeshSlots(transform, "Slash", slashMesh, slashMaterial, 8, false, _materials, Color.white);
                _claws = new FxMeshSlots(transform, "Claw", clawMesh, slashMaterial, 12, false, _materials, Color.white);
            }

            if (columnMaterial != null)
            {
                _columns = new FxMeshSlots(transform, "Column", columnMesh, columnMaterial, 4, true, _materials, FxMeshes.Linear(FxPalette.Gold));
            }
        }

        private void Slash(Vector3 position, Vector3 direction, float scale)
        {
            if (_slashes == null)
            {
                return;
            }

            var forward = Flat(direction);
            if (position.y < LiftBelow)
            {
                position.y = HitHeight;
            }

            _flip = !_flip;
            var side = _flip ? 1f : -1f;
            var rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(0f, 0f, _random.Range(8f, 22f) * side);
            var s = Mathf.Clamp(scale, 0.25f, 4f);
            _slashes.Spawn(position, rotation, new Vector3(s * side, s, s), 0f, _slashSeconds, _slashIntensity);
            var motes = _pools[(int)VfxKind.Slash];
            if (motes != null)
            {
                motes.Play(position, forward, s);
            }
        }

        private void Claw(Vector3 position, Vector3 direction, float scale)
        {
            if (_claws == null)
            {
                return;
            }

            var forward = Flat(direction);
            if (position.y < LiftBelow)
            {
                position.y = HitHeight;
            }

            _flip = !_flip;
            var side = _flip ? 1f : -1f;
            var rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(0f, 0f, _random.Range(18f, 32f) * side);
            var s = Mathf.Clamp(scale, 0.25f, 4f);
            for (var i = 0; i < 3; i++)
            {
                var k = 0.84f + 0.16f * i;
                var lift = rotation * new Vector3(0f, (i - 1) * 0.07f * s, 0f);
                _claws.Spawn(position + lift, rotation, new Vector3(s * k * side, s * k, s * k), i * _clawStagger, _clawSeconds, _clawIntensity);
            }

            var bits = _pools[(int)VfxKind.ClawSlash];
            if (bits != null)
            {
                bits.Play(position, forward, s);
            }
        }

        private void LevelUp(Vector3 position, float scale)
        {
            var s = Mathf.Clamp(scale, 0.3f, 2f);
            var ground = new Vector3(position.x, 0.02f, position.z);
            var now = Time.unscaledTime;
            if (now < _levelUpReadyAt)
            {
                var sparks = _pools[(int)VfxKind.GoldSparks];
                if (sparks != null)
                {
                    sparks.Play(ground + Vector3.up * 0.3f, Vector3.up, s * 0.6f);
                }

                return;
            }

            _levelUpReadyAt = now + _levelUpGap;
            if (_columns != null)
            {
                _columns.Spawn(ground, Quaternion.identity, new Vector3(0.9f * s, _columnHeight * s, 0.9f * s), 0f, _columnSeconds, _columnIntensity);
                _columns.Spawn(ground, Quaternion.Euler(0f, 90f, 0f), new Vector3(0.45f * s, _columnHeight * 1.15f * s, 0.45f * s), 0f, _columnSeconds * 0.9f, _columnIntensity * 1.3f);
            }

            var pool = _pools[(int)VfxKind.LevelUp];
            if (pool != null)
            {
                pool.Play(ground, Vector3.up, s);
            }

            if (_burns != null)
            {
                _burns.Burn(ground + Vector3.up * 0.35f, FxPalette.LightGold, _levelUpLight, 4f * s, 0.45f);
            }
        }

        private void Crumble(Vector3 position, Vector3 direction, float scale)
        {
            if (_crumble == null)
            {
                return;
            }

            _crumble.Play(position, direction, scale);
            if (_flashes != null && scale <= _crumbleFlashScale)
            {
                _flashes.Flash(new Vector3(position.x, 0.9f, position.z), FxPalette.LightEmber, 0.45f, 2.4f * Mathf.Max(0.6f, scale), 0.2f);
            }
        }

        private void Light(VfxKind kind, Vector3 position, float scale, bool night)
        {
            if (_flashes == null)
            {
                return;
            }

            var s = Mathf.Clamp(scale, 0.3f, 3f);
            switch (kind)
            {
                case VfxKind.DeathBurst:
                    _flashes.Flash(position + Vector3.up * 0.3f, HitTones.For(night).DeathLight, 1.3f, 2.6f * s, 0.16f);
                    break;
                case VfxKind.CleanseRing:
                    _flashes.Flash(new Vector3(position.x, 1.2f, position.z), FxPalette.LightGold, _ringFlash, Mathf.Min(9f * s, 12f), _ringFlashSeconds);
                    break;
                case VfxKind.WolfTransform:
                    _flashes.Flash(position, FxPalette.LightWolf, 7f, 8f * s, 0.9f);
                    break;
                case VfxKind.MouthCollapse:
                    _burns.Burn(new Vector3(position.x, 1f, position.z), FxPalette.LightEmber, _collapseBurn, Mathf.Min(10f * s, 12f), _collapseBurnSeconds);
                    break;
            }
        }

        private static Vector3 Flat(Vector3 direction)
        {
            var flat = new Vector3(direction.x, 0f, direction.z);
            return flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
        }
    }
}
