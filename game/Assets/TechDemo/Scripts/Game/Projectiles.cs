using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal sealed class Projectiles
    {
        private const int BoltCapacity = 48;
        private const int SlagCapacity = 32;
        private const int PatchCapacity = 24;
        private const float BoltSpeed = 30f;
        private const float BoltTurn = 14f;
        private const float BoltHitSqr = 0.42f;
        private const float BoltLife = 0.95f;
        private const float BoltFade = 0.16f;
        private const float BoltKnock = 2.6f;
        private const float BoltStun = 0.15f;
        private const float BoltMuzzle = 1.25f;
        private const float BoltLength = 0.8f;
        private const float BoltThickness = 0.055f;
        private const float SlagGravity = 16f;
        private const float SlagSize = 0.42f;
        private const float SlagRadius = 1.8f;
        private const float SlagDamage = 12f;
        private const float SlagKnock = 3.5f;
        private const float SlagEmberEvery = 0.08f;
        private const float SlagGrace = 0.6f;
        private const float PatchSeconds = 4.5f;
        private const float PatchTick = 0.3f;
        private const float PatchDamage = 3.2f;
        private const float PatchRadius = 1.6f;
        private const float PatchEmberEvery = 0.45f;
        private const float PatchLift = 0.03f;

        private readonly Roster _roster;
        private readonly Combat _combat;
        private readonly SeededRandom _random;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly int[] _near = new int[16];
        private readonly int _patchColorId;

        private readonly Transform[] _boltBodies = new Transform[BoltCapacity];
        private readonly MeshRenderer[] _boltMeshes = new MeshRenderer[BoltCapacity];
        private readonly TrailRenderer[] _boltTrails = new TrailRenderer[BoltCapacity];
        private readonly Vector3[] _boltPositions = new Vector3[BoltCapacity];
        private readonly Vector3[] _boltVelocities = new Vector3[BoltCapacity];
        private readonly Unit[] _boltTargets = new Unit[BoltCapacity];
        private readonly int[] _boltTargetIds = new int[BoltCapacity];
        private readonly float[] _boltDamage = new float[BoltCapacity];
        private readonly float[] _boltLife = new float[BoltCapacity];
        private readonly float[] _boltFade = new float[BoltCapacity];
        private readonly bool[] _boltActive = new bool[BoltCapacity];

        private readonly Transform[] _slagBodies = new Transform[SlagCapacity];
        private readonly Vector3[] _slagPositions = new Vector3[SlagCapacity];
        private readonly Vector3[] _slagVelocities = new Vector3[SlagCapacity];
        private readonly float[] _slagEmber = new float[SlagCapacity];
        private readonly float[] _slagLife = new float[SlagCapacity];
        private readonly float[] _slagFlight = new float[SlagCapacity];
        private readonly Vector2[] _slagTargets = new Vector2[SlagCapacity];
        private readonly bool[] _slagActive = new bool[SlagCapacity];
        private readonly ThreatMarks _threats;

        private readonly Transform[] _patchBodies = new Transform[PatchCapacity];
        private readonly MeshRenderer[] _patchMeshes = new MeshRenderer[PatchCapacity];
        private readonly Vector2[] _patchCenters = new Vector2[PatchCapacity];
        private readonly float[] _patchLife = new float[PatchCapacity];
        private readonly float[] _patchTick = new float[PatchCapacity];
        private readonly float[] _patchEmber = new float[PatchCapacity];
        private readonly float[] _patchPhase = new float[PatchCapacity];
        private readonly bool[] _patchActive = new bool[PatchCapacity];

        public Projectiles(Roster roster, Combat combat, SeededRandom random, GameMaterials materials, ThreatMarks threats, Transform parent)
        {
            _roster = roster;
            _combat = combat;
            _random = random;
            _threats = threats;
            var root = new GameObject("Projectiles").transform;
            root.SetParent(parent, false);
            var boltMaterial = materials.Make(DemoPaths.WoodMaterial, DemoPaths.IronMaterial, GamePalette.BoltShaft, null);
            var trailMaterial = materials.Make(DemoPaths.FxAdditiveMaterial, DemoPaths.FxAlphaMaterial, Color.white, null);
            var slagMaterial = materials.Make(DemoPaths.FxAlphaMaterial, DemoPaths.FxAdditiveMaterial, GamePalette.MoltenCore, materials.Glow);
            var patchMaterial = materials.Make(DemoPaths.FxAlphaMaterial, DemoPaths.FxAdditiveMaterial, GamePalette.MoltenPool, materials.Splat);
            _patchColorId = GameMaterials.ColorProperty(patchMaterial);
            var trailColors = new Gradient();
            trailColors.SetKeys(
                new[] { new GradientColorKey(GamePalette.BoltTrail, 0f), new GradientColorKey(GamePalette.BoltTrail, 1f) },
                new[] { new GradientAlphaKey(GamePalette.BoltTrail.a, 0f), new GradientAlphaKey(0f, 1f) });
            var trailWidth = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            for (var i = 0; i < BoltCapacity; i++)
            {
                var body = MakeBody("Bolt", root, materials.Cube, boltMaterial, ShadowCastingMode.On, out var mesh);
                body.localScale = new Vector3(BoltThickness, BoltThickness, BoltLength);
                var trail = body.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trailMaterial;
                trail.time = 0.08f;
                trail.minVertexDistance = 0.08f;
                trail.widthMultiplier = 0.035f;
                trail.widthCurve = trailWidth;
                trail.colorGradient = trailColors;
                trail.numCapVertices = 0;
                trail.alignment = LineAlignment.View;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.emitting = false;
                trail.autodestruct = false;
                body.gameObject.SetActive(false);
                _boltBodies[i] = body;
                _boltMeshes[i] = mesh;
                _boltTrails[i] = trail;
            }
            for (var i = 0; i < SlagCapacity; i++)
            {
                var body = MakeBody("Slag", root, materials.Quad, slagMaterial, ShadowCastingMode.Off, out _);
                body.localScale = new Vector3(SlagSize, SlagSize, SlagSize);
                body.gameObject.SetActive(false);
                _slagBodies[i] = body;
            }
            for (var i = 0; i < PatchCapacity; i++)
            {
                var body = MakeBody("Molten Ground", root, materials.Quad, patchMaterial, ShadowCastingMode.Off, out var mesh);
                body.localScale = new Vector3(PatchRadius * 2.4f, PatchRadius * 2.4f, 1f);
                body.gameObject.SetActive(false);
                _patchBodies[i] = body;
                _patchMeshes[i] = mesh;
            }
        }

        public bool FireBolt(Unit source, Unit target, float damage)
        {
            var slot = -1;
            for (var i = 0; i < BoltCapacity; i++)
            {
                if (!_boltActive[i] && _boltFade[i] <= 0f)
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0)
            {
                return false;
            }
            var facing = new Vector3(source.Facing.x, 0f, source.Facing.y);
            var from = source.World + Vector3.up * (BoltMuzzle + source.Lift) + facing * 0.35f;
            var to = target.Chest;
            var direction = to - from;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : facing;
            _boltPositions[slot] = from;
            _boltVelocities[slot] = direction * BoltSpeed;
            _boltTargets[slot] = target;
            _boltTargetIds[slot] = target.Id;
            _boltDamage[slot] = damage;
            _boltLife[slot] = BoltLife;
            _boltActive[slot] = true;
            var body = _boltBodies[slot];
            body.gameObject.SetActive(true);
            body.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            _boltMeshes[slot].enabled = true;
            var trail = _boltTrails[slot];
            trail.Clear();
            trail.emitting = true;
            _combat.Effect(VfxKind.BoltTrail, from, direction, 1f);
            _combat.Sound(SfxKind.Bolt, from, 0.5f, 0.05f);
            return true;
        }

        public bool LobSlag(Vector3 from, Vector3 to, float flightTime)
        {
            var slot = -1;
            for (var i = 0; i < SlagCapacity; i++)
            {
                if (!_slagActive[i])
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0)
            {
                return false;
            }
            flightTime = Mathf.Max(0.3f, flightTime);
            var velocity = (to - from) / flightTime;
            velocity.y = (to.y - from.y + 0.5f * SlagGravity * flightTime * flightTime) / flightTime;
            _slagPositions[slot] = from;
            _slagVelocities[slot] = velocity;
            _slagEmber[slot] = 0f;
            _slagLife[slot] = flightTime + SlagGrace;
            _slagFlight[slot] = flightTime;
            _slagTargets[slot] = new Vector2(to.x, to.z);
            _slagActive[slot] = true;
            var body = _slagBodies[slot];
            body.position = from;
            body.gameObject.SetActive(true);
            return true;
        }

        public void Tick(float deltaTime, Quaternion facingCamera)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            TickBolts(deltaTime);
            TickSlag(deltaTime, facingCamera);
            TickPatches(deltaTime);
        }

        private static Transform MakeBody(string name, Transform parent, Mesh mesh, Material material, ShadowCastingMode shadows, out MeshRenderer renderer)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
            renderer.receiveShadows = shadows == ShadowCastingMode.On;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return host.transform;
        }

        private void TickBolts(float deltaTime)
        {
            for (var i = 0; i < BoltCapacity; i++)
            {
                if (!_boltActive[i])
                {
                    if (_boltFade[i] > 0f)
                    {
                        _boltFade[i] -= deltaTime;
                        if (_boltFade[i] <= 0f)
                        {
                            _boltBodies[i].gameObject.SetActive(false);
                        }
                    }
                    continue;
                }
                _boltLife[i] -= deltaTime;
                var position = _boltPositions[i];
                var velocity = _boltVelocities[i];
                var target = _boltTargets[i];
                if (target != null && target.Alive && target.Id == _boltTargetIds[i])
                {
                    var toTarget = target.Chest - position;
                    if (toTarget.sqrMagnitude <= BoltHitSqr)
                    {
                        HitBolt(i, target, velocity);
                        continue;
                    }
                    velocity = Vector3.RotateTowards(velocity, toTarget, BoltTurn * deltaTime, 0f);
                }
                else
                {
                    _boltTargets[i] = null;
                    var stray = FindStray(position);
                    if (stray != null)
                    {
                        HitBolt(i, stray, velocity);
                        continue;
                    }
                }
                position += velocity * deltaTime;
                _boltPositions[i] = position;
                _boltVelocities[i] = velocity;
                if (_boltLife[i] <= 0f || position.y <= 0f)
                {
                    EndBolt(i);
                    continue;
                }
                _boltBodies[i].SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            }
        }

        private Unit FindStray(Vector3 position)
        {
            var found = _roster.Hash.Query(new Vector2(position.x, position.z), 0.7f, _near);
            var units = _roster.HashUnits;
            for (var i = 0; i < found; i++)
            {
                var unit = units[_near[i]];
                if (unit != null && unit.Alive && !unit.Asleep && unit.Team == Team.Rust && Mathf.Abs(unit.Chest.y - position.y) < 1.1f)
                {
                    return unit;
                }
            }
            return null;
        }

        private void HitBolt(int slot, Unit target, Vector3 velocity)
        {
            var flat = new Vector2(velocity.x, velocity.z);
            flat = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector2.right;
            _combat.Strike(target, null, _boltDamage[slot], flat, BoltKnock, 0f, BoltStun, false);
            EndBolt(slot);
        }

        private void EndBolt(int slot)
        {
            _boltActive[slot] = false;
            _boltTargets[slot] = null;
            _boltMeshes[slot].enabled = false;
            _boltTrails[slot].emitting = false;
            _boltFade[slot] = BoltFade;
        }

        private void TickSlag(float deltaTime, Quaternion facingCamera)
        {
            for (var i = 0; i < SlagCapacity; i++)
            {
                if (!_slagActive[i])
                {
                    continue;
                }
                var velocity = _slagVelocities[i];
                velocity.y -= SlagGravity * deltaTime;
                var position = _slagPositions[i] + velocity * deltaTime;
                _slagVelocities[i] = velocity;
                _slagPositions[i] = position;
                _slagLife[i] -= deltaTime;
                _slagEmber[i] -= deltaTime;
                if (_slagEmber[i] <= 0f)
                {
                    _slagEmber[i] = SlagEmberEvery;
                    _combat.Effect(VfxKind.SlagSplash, position, -velocity.normalized, 0.25f);
                }
                if ((position.y <= 0.05f && velocity.y < 0f) || _slagLife[i] <= 0f)
                {
                    Splash(i, position);
                    continue;
                }
                _slagBodies[i].SetPositionAndRotation(position, facingCamera);
                var left = _slagLife[i] - SlagGrace;
                _threats.Add(ThreatArea.Disc(_slagTargets[i], SlagRadius), ThreatArea.Fill(_slagFlight[i] - left, _slagFlight[i]));
            }
        }

        private void Splash(int slot, Vector3 position)
        {
            _slagActive[slot] = false;
            _slagBodies[slot].gameObject.SetActive(false);
            position.y = 0f;
            _combat.Effect(VfxKind.SlagSplash, position, Vector3.up, 1.2f);
            _combat.Sound(SfxKind.Slag, position, 0.75f, 0.05f);
            var center = new Vector2(position.x, position.z);
            _combat.Evade(ThreatArea.Disc(center, SlagRadius));
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (!unit.Alive)
                {
                    continue;
                }
                var offset = unit.Position - center;
                var distance = offset.magnitude;
                var reach = SlagRadius + unit.Radius;
                if (distance > reach)
                {
                    continue;
                }
                var direction = distance > 0.001f ? offset / distance : Vector2.up;
                _combat.Strike(unit, null, SlagDamage * (1f - 0.5f * distance / reach), direction, SlagKnock, 0f, 0.1f, false);
            }
            StartPatch(center);
        }

        private void StartPatch(Vector2 center)
        {
            var slot = 0;
            var oldest = float.MaxValue;
            for (var i = 0; i < PatchCapacity; i++)
            {
                if (!_patchActive[i])
                {
                    slot = i;
                    break;
                }
                if (_patchLife[i] < oldest)
                {
                    oldest = _patchLife[i];
                    slot = i;
                }
            }
            _patchActive[slot] = true;
            _patchCenters[slot] = center;
            _patchLife[slot] = PatchSeconds;
            _patchTick[slot] = PatchTick;
            _patchEmber[slot] = 0f;
            _patchPhase[slot] = _random.Range(0f, 6.28f);
            var body = _patchBodies[slot];
            body.SetPositionAndRotation(new Vector3(center.x, PatchLift + slot * 0.0005f, center.y), Quaternion.Euler(90f, _random.Range(0f, 360f), 0f));
            body.gameObject.SetActive(true);
            Paint(slot, 0f);
        }

        private void TickPatches(float deltaTime)
        {
            for (var i = 0; i < PatchCapacity; i++)
            {
                if (!_patchActive[i])
                {
                    continue;
                }
                _patchLife[i] -= deltaTime;
                if (_patchLife[i] <= 0f)
                {
                    _patchActive[i] = false;
                    _patchBodies[i].gameObject.SetActive(false);
                    continue;
                }
                var age = PatchSeconds - _patchLife[i];
                var fade = Mathf.Clamp01(age / 0.12f) * Mathf.Clamp01(_patchLife[i] / 1.4f);
                var flicker = 0.85f + 0.15f * Mathf.Sin(age * 9f + _patchPhase[i]) * Mathf.Sin(age * 3.7f + _patchPhase[i] * 2f);
                Paint(i, fade * flicker);
                _patchTick[i] -= deltaTime;
                if (_patchTick[i] <= 0f)
                {
                    _patchTick[i] += PatchTick;
                    BurnInside(_patchCenters[i]);
                }
                _patchEmber[i] -= deltaTime;
                if (_patchEmber[i] <= 0f)
                {
                    _patchEmber[i] = PatchEmberEvery;
                    var center = _patchCenters[i];
                    _combat.Effect(VfxKind.SlagSplash, new Vector3(center.x, 0.1f, center.y), Vector3.up, 0.4f * fade + 0.15f);
                }
            }
        }

        private void Paint(int slot, float strength)
        {
            var color = GamePalette.MoltenPool;
            color.a *= strength;
            color.r *= 0.6f + 0.4f * strength;
            color.g *= 0.4f + 0.6f * strength;
            _block.SetColor(_patchColorId, color);
            _patchMeshes[slot].SetPropertyBlock(_block);
        }

        private void BurnInside(Vector2 center)
        {
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (!unit.Alive || unit.Airborne)
                {
                    continue;
                }
                var reach = PatchRadius + unit.Radius * 0.5f;
                if ((unit.Position - center).sqrMagnitude <= reach * reach)
                {
                    _combat.Burn(unit, PatchDamage);
                }
            }
        }
    }
}
