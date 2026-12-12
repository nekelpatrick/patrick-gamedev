using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class VfxLibrary : MonoBehaviour
    {
        private const int KindCount = (int)VfxKind.MouthCollapse + 1;
        private const float LiftBelow = 0.15f;
        private const float HitHeight = 0.9f;

        [SerializeField] private int _seed = 1337;
        [SerializeField] private bool _ambientEnabled = true;
        [SerializeField] private float _slashSeconds = 0.13f;
        [SerializeField] private float _slashIntensity = 3.2f;
        [SerializeField] private float _clawSeconds = 0.16f;
        [SerializeField] private float _clawIntensity = 2.4f;
        [SerializeField] private float _clawStagger = 0.025f;
        [SerializeField] private float _columnSeconds = 1.6f;
        [SerializeField] private float _columnHeight = 7f;
        [SerializeField] private float _nightBlendSeconds = 4f;
        [SerializeField] private int _flashLights = 8;
        [SerializeField] private int _burnLights = 6;

        private readonly FxPool[] _pools = new FxPool[KindCount];
        private DemoContext _context;
        private FxMaterials _materials;
        private FxMeshSlots _slashes;
        private FxMeshSlots _claws;
        private FxMeshSlots _columns;
        private FxLights _flashes;
        private FxLights _burns;
        private FxGoldStream _goldStream;
        private FxAmbient _ambient;
        private SeededRandom _random;
        private Transform _ground;
        private float _night;
        private bool _flip;
        private bool _built;

        public float CleanseRingRadius => FxRecipes.CleanseRadius;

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

            TryBuild(VfxKind.HitSpark, () => FxRecipes.HitSpark(transform, _materials, _ground, _random));
            TryBuild(VfxKind.Blood, () => FxRecipes.Blood(transform, _materials, _ground, _random));
            TryBuild(VfxKind.RustFlakes, () => FxRecipes.RustFlakes(transform, _materials, _ground, _random));
            TryBuild(VfxKind.Dust, () => FxRecipes.Dust(transform, _materials, _ground, _random));
            TryBuild(VfxKind.Slash, () => FxRecipes.SlashMotes(transform, _materials, _random));
            TryBuild(VfxKind.ClawSlash, () => FxRecipes.ClawBits(transform, _materials, _random));
            TryBuild(VfxKind.DeathBurst, () => FxRecipes.DeathBurst(transform, _materials, _ground, _random));
            TryBuild(VfxKind.GoldSparks, () => FxRecipes.GoldSparks(transform, _materials, _random));
            TryBuild(VfxKind.LevelUp, () => FxRecipes.LevelUp(transform, _materials, _random));
            TryBuild(VfxKind.CleanseRing, () => FxRecipes.CleanseRing(transform, _materials, _random));
            TryBuild(VfxKind.WolfTransform, () => FxRecipes.WolfTransform(transform, _materials, _random));
            TryBuild(VfxKind.BoltTrail, () => FxRecipes.BoltTrail(transform, _materials, _random));
            TryBuild(VfxKind.SlagSplash, () => FxRecipes.SlagSplash(transform, _materials, _ground, _random));
            TryBuild(VfxKind.Embers, () => FxRecipes.Embers(transform, _materials, _random));
            TryBuild(VfxKind.MouthCollapse, () => FxRecipes.MouthCollapse(transform, _materials, _ground, _random));

            try
            {
                BuildMeshes();
                _flashes = new FxLights(transform, _flashLights);
                _burns = new FxLights(transform, _burnLights);
                _goldStream = new FxGoldStream(transform, _materials, _random);
                if (_ambientEnabled)
                {
                    _ambient = new FxAmbient(transform, _materials);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            _night = -1f;
            _built = true;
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
            }

            var index = (int)kind;
            if (index < 0 || index >= _pools.Length || _pools[index] == null)
            {
                return;
            }

            _pools[index].Play(position, direction, scale);
            Light(kind, position, scale);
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

            if (_ambient != null)
            {
                var rig = _context != null ? _context.CameraRig : null;
                var focus = rig != null ? rig.FocusPoint : Vector3.zero;
                var game = _context != null ? _context.Game : null;
                var target = game != null && game.IsNight ? 1f : 0f;
                _night = _night < 0f ? target : Mathf.MoveTowards(_night, target, Time.unscaledDeltaTime / Mathf.Max(0.1f, _nightBlendSeconds));
                _ambient.Tick(focus, _night);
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

        private void TryBuild(VfxKind kind, Func<FxPool> recipe)
        {
            try
            {
                _pools[(int)kind] = recipe();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void BuildMeshes()
        {
            var slashMesh = FxMeshes.Crescent("Slash", 28, 150f, 2.2f, 0.7f, new Vector3(0f, 0f, -1.17f), new Color(0.55f, 0.45f, 0.3f), FxPalette.WarmWhite, FxPalette.Gold);
            var clawMesh = FxMeshes.Crescent("Claw", 24, 120f, 2f, 0.16f, new Vector3(0f, 0f, -1.1f), new Color(0.5f, 0.05f, 0.03f), FxPalette.Bone, FxPalette.WolfRed);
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
                _slashes = new FxMeshSlots(transform, "Slash", slashMesh, slashMaterial, 8, false, _materials);
                _claws = new FxMeshSlots(transform, "Claw", clawMesh, slashMaterial, 12, false, _materials);
            }

            if (columnMaterial != null)
            {
                _columns = new FxMeshSlots(transform, "Column", columnMesh, columnMaterial, 4, true, _materials);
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
            var s = Mathf.Clamp(scale, 0.3f, 3f);
            var ground = new Vector3(position.x, 0.02f, position.z);
            if (_columns != null)
            {
                _columns.Spawn(ground, Quaternion.identity, new Vector3(0.95f * s, _columnHeight * s, 0.95f * s), 0f, _columnSeconds, 1.5f);
                _columns.Spawn(ground, Quaternion.Euler(0f, 90f, 0f), new Vector3(0.42f * s, _columnHeight * 1.2f * s, 0.42f * s), 0f, _columnSeconds * 0.92f, 2.3f);
            }

            var pool = _pools[(int)VfxKind.LevelUp];
            if (pool != null)
            {
                pool.Play(ground, Vector3.up, s);
            }

            if (_burns != null)
            {
                _burns.Burn(ground + Vector3.up * 1.5f, FxPalette.LightGold, 4.5f, 9f * s, 1.5f);
            }
        }

        private void Light(VfxKind kind, Vector3 position, float scale)
        {
            if (_flashes == null)
            {
                return;
            }

            var s = Mathf.Clamp(scale, 0.3f, 3f);
            switch (kind)
            {
                case VfxKind.DeathBurst:
                    _flashes.Flash(position + Vector3.up * 0.3f, FxPalette.LightEmber, 4.5f, 5f * s, 0.22f);
                    break;
                case VfxKind.CleanseRing:
                    _flashes.Flash(new Vector3(position.x, 1.2f, position.z), FxPalette.LightGold, 3.2f, 9f * s, 0.9f);
                    break;
                case VfxKind.WolfTransform:
                    _flashes.Flash(position, FxPalette.LightWolf, 7f, 8f * s, 0.9f);
                    break;
                case VfxKind.SlagSplash:
                    _burns.Burn(new Vector3(position.x, 0.6f, position.z), FxPalette.LightEmber, 4f, 5f * s, 3f);
                    break;
                case VfxKind.MouthCollapse:
                    _burns.Burn(new Vector3(position.x, 1f, position.z), FxPalette.LightEmber, 6f, 10f * s, 2.8f);
                    break;
            }
        }

        private static Vector3 Flat(Vector3 direction)
        {
            var flat = new Vector3(direction.x, 0f, direction.z);
            return flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
        }

        public void CleanseWave(UnityEngine.Vector3 origin, float maxRadius, float seconds)
        {
        }

        public void SetRegionMurk(int region, float amount)
        {
        }
    }
}
