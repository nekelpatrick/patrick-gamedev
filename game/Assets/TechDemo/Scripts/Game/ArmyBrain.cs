using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class ArmyBrain : MonoBehaviour
    {
        [SerializeField] private UnitTuning _templar = new UnitTuning(160f, 4.6f, 0.42f, 2f, 16f, 1.5f, 0.22f, 0.85f, 3f, 0.7f, 0);
        [SerializeField] private UnitTuning _crossbowman = new UnitTuning(80f, 4.4f, 0.38f, 1.2f, 24f, 14f, 0.25f, 1.1f, 2.6f, 1f, 0);
        [SerializeField] private UnitTuning _chaplain = new UnitTuning(90f, 4.2f, 0.38f, 1.2f, 8f, 1.3f, 0.25f, 1.3f, 2f, 0.9f, 0);
        [SerializeField] private UnitTuning _aldeao = new UnitTuning(40f, 4.3f, 0.36f, 1f, 8f, 1.2f, 0.3f, 1.15f, 2.2f, 1f, 0);
        [SerializeField] private UnitTuning _aldea = new UnitTuning(35f, 4.3f, 0.34f, 0.9f, 0f, 0f, 0f, 0f, 0f, 1f, 0);
        [SerializeField] private float _engageRadius = 7f;
        [SerializeField] private float _leashRadius = 10f;
        [SerializeField] private float _rangedReachBonus = 4f;
        [SerializeField] private float _campEngageRadius = 6.5f;
        [SerializeField] private float _campLeash = 8.5f;
        [SerializeField] private float _slotSpacing = 1.5f;
        [SerializeField] private float _slotDepth = 2.2f;
        [SerializeField] private int _slotColumns = 4;
        [SerializeField] private float _campRadius = 2.4f;
        [SerializeField] private float _jitter = 0.35f;
        [SerializeField] private float _meleeArc = 100f;
        [SerializeField] private float _bashCooldown = 4f;
        [SerializeField] private float _bashDamage = 10f;
        [SerializeField] private float _bashKnock = 9f;
        [SerializeField] private float _bashStun = 0.6f;
        [SerializeField] private float _bashReach = 1.8f;
        [SerializeField] private float _kiteDistance = 3f;
        [SerializeField] private float _chaplainGuard = 2.6f;
        [SerializeField] private float _healRadius = 5f;
        [SerializeField] private float _healPerSecond = 4f;
        [SerializeField] private float _breadRadius = 4f;
        [SerializeField] private float _breadPerSecond = 2f;
        [SerializeField] private float _aldeaShy = 2.6f;
        [SerializeField] private float _healSparkEvery = 1.4f;
        [SerializeField] private float _lanternRange = 7f;
        [SerializeField] private float _lanternIntensity = 1.7f;
        [SerializeField] private float _lanternNightBoost = 0.9f;
        [SerializeField] private float _lanternHeight = 0.95f;
        [SerializeField] private float _lanternBurnEvery = 0.5f;
        [SerializeField] private float _lanternBurnRadius = 3f;
        [SerializeField] private float _torchRange = 4f;
        [SerializeField] private float _torchIntensity = 0.4f;
        [SerializeField] private float _torchHeight = 1.1f;
        [SerializeField] private float _torchForward = 0.9f;
        [SerializeField] private float _commanderLightRange = 6.5f;
        [SerializeField] private float _commanderLightIntensity = 1.4f;
        [SerializeField] private float _commanderLightHeight = 2.6f;
        [SerializeField] private float _commanderLightForward = -0.3f;
        [SerializeField] private Color _commanderNightColor = new Color(0.62f, 0.44f, 0.28f, 1f);
        [SerializeField] private float _arrivalBoost = 1.35f;
        [SerializeField] private float _footingShare = 1f;
        [SerializeField] private float _thinkEvery = 0.25f;
        [SerializeField] private float _headingTurn = 1.6f;
        [SerializeField] private float _stageReach = 7f;
        [SerializeField] private float _stageRadius = 2.5f;
        [SerializeField] private float _stageStagger = 0.8f;
        [SerializeField] private float _stageClearDegrees = 62f;
        [SerializeField] private float _stageRobedRadius = 5.5f;
        [SerializeField] private float _evadeFill = 0.35f;
        [SerializeField] private float _evadeSpeed = 1.2f;

        private const int StageCapacity = 32;
        private const float BoltRetry = 0.2f;

        private readonly Stack<Light> _lanterns = new Stack<Light>(8);
        private readonly Unit[] _staged = new Unit[StageCapacity];
        private readonly Vector2[] _stageSpots = new Vector2[StageCapacity];
        private int _stagedCount;
        private DemoGame _game;
        private Roster _roster;
        private Combat _combat;
        private Projectiles _projectiles;
        private SeededRandom _random;
        private Transform _lanternRoot;
        private Light _commanderLight;
        private Vector2 _heading = Vector2.up;
        private float _healSparkTimer;

        public void Setup(DemoGame game, Roster roster, Combat combat, Projectiles projectiles, SeededRandom random)
        {
            _game = game;
            _roster = roster;
            _combat = combat;
            _projectiles = projectiles;
            _random = random;
            _lanternRoot = new GameObject("Lanterns").transform;
            _lanternRoot.SetParent(transform, false);
            for (var i = 0; i < 10; i++)
            {
                _lanterns.Push(MakeLantern());
            }
            _commanderLight = MakeLantern();
            _commanderLight.name = "Commander Light";
            _commanderLight.range = _commanderLightRange;
            _commanderLight.enabled = true;
        }

        public UnitTuning TuningOf(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Crossbowman:
                    return _crossbowman;
                case UnitKind.Chaplain:
                    return _chaplain;
                case UnitKind.Aldeao:
                    return _aldeao;
                case UnitKind.Aldea:
                    return _aldea;
                default:
                    return _templar;
            }
        }

        public Unit Recruit(UnitKind kind, Vector2 position, bool arriving)
        {
            var unit = _roster.Spawn(kind, Team.Order, TuningOf(kind), position);
            unit.Offset = _random.InsideUnitCircle() * _jitter;
            unit.Speed = unit.Tuning.Speed * _random.Range(0.94f, 1.06f);
            unit.Arriving = arriving;
            unit.ThinkTimer = _random.Range(0f, _thinkEvery);
            unit.BurnTimer = _random.Range(0f, _lanternBurnEvery);
            if (kind == UnitKind.Chaplain)
            {
                unit.Lantern = TakeLantern(_lanternRange);
            }
            else if (kind == UnitKind.Aldeao || kind == UnitKind.Aldea)
            {
                unit.Lantern = TakeLantern(_torchRange);
            }
            return unit;
        }

        public void Tick(float deltaTime, float now, Unit commander, bool commanderDown, bool night, float nightBlend, Vector2 beacon, float beaconRadius)
        {
            FadeFallenLanterns(deltaTime);
            if (deltaTime <= 0f)
            {
                return;
            }
            UpdateHeading(commander, deltaTime);
            TickCommanderLight(commander, commanderDown, nightBlend, deltaTime);
            var order = _roster.Order;
            var allies = 0;
            for (var i = 0; i < order.Count; i++)
            {
                if (order[i] != commander && order[i].Alive)
                {
                    allies++;
                }
            }
            var slot = 0;
            slot = AssignSlots(order, commander, UnitKind.Templar, slot);
            slot = AssignSlots(order, commander, UnitKind.Aldeao, slot);
            slot = AssignSlots(order, commander, UnitKind.Chaplain, slot);
            slot = AssignSlots(order, commander, UnitKind.Aldea, slot);
            AssignSlots(order, commander, UnitKind.Crossbowman, slot);
            var ring = Mathf.Max(_campRadius, beaconRadius);
            var leash = night ? beacon : commander.Position;
            var engage = night ? _campEngageRadius + (ring - _campRadius) : _engageRadius;
            var leashLimit = night ? _campLeash + (ring - _campRadius) : _leashRadius;
            var healSpark = false;
            _healSparkTimer -= deltaTime;
            if (_healSparkTimer <= 0f)
            {
                _healSparkTimer = _healSparkEvery;
                healSpark = true;
            }
            var survivor = _game != null ? _game.Survivor : null;
            var staging = survivor != null && survivor.Releasing;
            if (!staging)
            {
                _stagedCount = 0;
            }
            var stageCenter = staging ? survivor.ManPosition : Vector2.zero;
            var toCamera = new Vector2(-CardView.Forward.x, -CardView.Forward.z);
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (unit == commander || !unit.Alive)
                {
                    continue;
                }
                var home = night ? CampSlot(unit.Slot, allies, beacon, ring, now, unit) : MarchSlot(unit.Slot, allies, commander.Position, now, unit);
                var staged = staging && StageSpot(unit, stageCenter, toCamera, ref home);
                StepAlly(unit, home, leash, engage, leashLimit, deltaTime, staged, stageCenter);
                if (unit.Kind == UnitKind.Chaplain)
                {
                    Heal(unit, commander, commanderDown, deltaTime, healSpark, _healRadius, _healPerSecond, 0.35f);
                    Swing(unit, nightBlend, now, deltaTime);
                    Burn(unit, deltaTime);
                }
                else if (unit.Kind == UnitKind.Aldea)
                {
                    Heal(unit, commander, commanderDown, deltaTime, healSpark, _breadRadius, _breadPerSecond, 0.22f);
                }
                if (unit.Lantern != null && unit.Kind != UnitKind.Chaplain)
                {
                    Carry(unit, nightBlend, deltaTime);
                }
            }
        }

        private Light TakeLantern(float range)
        {
            var lantern = _lanterns.Count > 0 ? _lanterns.Pop() : MakeLantern();
            lantern.range = range;
            lantern.intensity = 0f;
            lantern.enabled = true;
            return lantern;
        }

        private void TickCommanderLight(Unit commander, bool down, float nightBlend, float deltaTime)
        {
            if (_commanderLight == null)
            {
                return;
            }
            _commanderLight.transform.position = commander.World + new Vector3(0f, _commanderLightHeight + commander.Lift, -_commanderLightForward);
            _commanderLight.color = Color.Lerp(GamePalette.Lantern, _commanderNightColor, nightBlend);
            var target = down ? 0f : _commanderLightIntensity * (1f + 0.4f * nightBlend);
            _commanderLight.intensity = Mathf.MoveTowards(_commanderLight.intensity, target, deltaTime * 3f);
        }

        private void Carry(Unit unit, float nightBlend, float deltaTime)
        {
            var lantern = unit.Lantern;
            lantern.transform.position = unit.World + new Vector3(0f, _torchHeight + unit.Lift, -_torchForward);
            var target = _torchIntensity * (1f + _lanternNightBoost * nightBlend);
            lantern.intensity = Mathf.MoveTowards(lantern.intensity, target, deltaTime * 4f);
        }

        private Light MakeLantern()
        {
            var host = new GameObject("Lantern");
            host.transform.SetParent(_lanternRoot, false);
            var lantern = host.AddComponent<Light>();
            lantern.type = LightType.Point;
            lantern.color = GamePalette.Lantern;
            lantern.range = _lanternRange;
            lantern.intensity = 0f;
            lantern.shadows = LightShadows.None;
            lantern.renderMode = LightRenderMode.Auto;
            lantern.enabled = false;
            return lantern;
        }

        private void FadeFallenLanterns(float deltaTime)
        {
            var dying = _roster.Dying;
            for (var i = 0; i < dying.Count; i++)
            {
                var unit = dying[i];
                var lantern = unit.Lantern;
                if (lantern == null)
                {
                    continue;
                }
                lantern.intensity = Mathf.Max(0f, lantern.intensity - deltaTime * 3f);
                if (lantern.intensity > 0f && unit.DeathTimer > 0.2f)
                {
                    continue;
                }
                lantern.enabled = false;
                _lanterns.Push(lantern);
                unit.Lantern = null;
            }
        }

        private void UpdateHeading(Unit commander, float deltaTime)
        {
            var move = commander.Move;
            if (move.sqrMagnitude < 1f)
            {
                return;
            }
            var wanted = move.normalized;
            var blended = Vector2.Lerp(_heading, wanted, Mathf.Min(1f, _headingTurn * deltaTime));
            if (blended.sqrMagnitude > 0.0001f)
            {
                _heading = blended.normalized;
            }
        }

        private int AssignSlots(List<Unit> order, Unit commander, UnitKind kind, int slot)
        {
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (unit != commander && unit.Alive && unit.Kind == kind)
                {
                    unit.Slot = slot++;
                }
            }
            return slot;
        }

        private Vector2 MarchSlot(int slot, int count, Vector2 leader, float now, Unit unit)
        {
            var columns = Mathf.Max(1, _slotColumns);
            var row = slot / columns;
            var column = slot % columns;
            var inRow = Mathf.Min(columns, count - row * columns);
            var lateral = (column - (inRow - 1) * 0.5f) * _slotSpacing;
            var back = _slotDepth + row * _slotSpacing * 0.9f;
            var right = new Vector2(_heading.y, -_heading.x);
            var sway = new Vector2(Mathf.Sin(now * 0.7f + unit.Phase), Mathf.Cos(now * 0.53f + unit.Phase * 1.3f)) * 0.22f;
            return _roster.ClampSide(leader + right * lateral - _heading * back + unit.Offset + sway, leader.y, unit.Radius);
        }

        private Vector2 CampSlot(int slot, int count, Vector2 camp, float ring, float now, Unit unit)
        {
            var share = count > 0 ? (float)slot / count : 0f;
            var angle = share * Mathf.PI * 2f + 0.4f;
            var radius = ring + (slot % 2) * 0.9f;
            var sway = Mathf.Sin(now * 0.6f + unit.Phase) * 0.15f;
            return _roster.Clamp(camp + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius + sway) + unit.Offset * 0.5f);
        }

        private bool StageSpot(Unit unit, Vector2 center, Vector2 toCamera, ref Vector2 home)
        {
            for (var i = 0; i < _stagedCount; i++)
            {
                if (_staged[i] == unit)
                {
                    home = _stageSpots[i];
                    return true;
                }
            }
            var reach = StageRing.Robed(unit.Kind) ? _stageReach * 2f : _stageReach;
            if (_stagedCount >= _staged.Length || (unit.Position - center).sqrMagnitude > reach * reach)
            {
                return false;
            }
            var radius = StageRing.Radius(unit.Kind, _stagedCount, _stageRadius, _stageStagger, _stageRobedRadius);
            var spot = _roster.Clamp(StageRing.Spot(center, toCamera, unit.Position, radius, _stageClearDegrees));
            _staged[_stagedCount] = unit;
            _stageSpots[_stagedCount] = spot;
            _stagedCount++;
            home = spot;
            return true;
        }

        private void StepStaged(Unit unit, Vector2 spot, Vector2 center, float speed, float deltaTime)
        {
            var target = unit.HasTarget ? unit.Target : null;
            if (target != null && unit.Kind != UnitKind.Aldea && unit.AttackCooldown <= 0f)
            {
                var reach = unit.Kind == UnitKind.Crossbowman ? unit.Tuning.Reach : unit.Tuning.Reach + unit.Radius + target.Radius;
                if ((target.Position - unit.Position).sqrMagnitude <= reach * reach)
                {
                    unit.Skill = 0;
                    StartWindup(unit, target);
                    return;
                }
            }
            UnitMotion.Approach(_roster, unit, spot, speed, 0.2f, deltaTime);
            if (unit.Move.sqrMagnitude < 0.2f)
            {
                UnitMotion.Turn(unit, StageRing.Watch(center, unit.Position, _heading), deltaTime);
            }
        }

        private void StepAlly(Unit unit, Vector2 home, Vector2 leash, float engage, float leashLimit, float deltaTime, bool staged, Vector2 stageCenter)
        {
            unit.AttackCooldown -= deltaTime;
            unit.SkillCooldown -= deltaTime;
            unit.StunTimer -= deltaTime;
            var fromLeash = (unit.Position - leash).sqrMagnitude;
            if (fromLeash > leashLimit * leashLimit)
            {
                unit.Returning = true;
                unit.SetTarget(null);
            }
            if (unit.Arriving && (unit.Position - home).sqrMagnitude < 6f)
            {
                unit.Arriving = false;
            }
            if (unit.Returning && (unit.Position - home).sqrMagnitude < 4f)
            {
                unit.Returning = false;
            }
            unit.ThinkTimer -= deltaTime;
            if (unit.ThinkTimer <= 0f)
            {
                unit.ThinkTimer = _thinkEvery;
                Think(unit, leash, engage);
            }
            if (unit.StunTimer > 0f || unit.Airborne)
            {
                UnitMotion.Brake(unit, deltaTime);
                return;
            }
            if (unit.Action != UnitAction.Idle)
            {
                StepAction(unit, deltaTime);
                return;
            }
            var stride = unit.Speed * (unit.Arriving || unit.Returning ? _arrivalBoost : 1f);
            var speed = stride * FootingMath.Share(unit.Footing, _footingShare);
            var threats = _game != null ? _game.Threats : null;
            if (threats != null && threats.Threatened(unit.Position, unit.Radius, _evadeFill, out var away))
            {
                UnitMotion.Walk(_roster, unit, away, stride * _evadeSpeed, deltaTime, false);
                return;
            }
            if (staged)
            {
                StepStaged(unit, home, stageCenter, speed, deltaTime);
                return;
            }
            if (unit.Kind == UnitKind.Aldea)
            {
                Tend(unit, home, speed, deltaTime);
                return;
            }
            var target = unit.HasTarget && !unit.Arriving && !unit.Returning ? unit.Target : null;
            if (target == null && HoldWall(unit, speed, deltaTime))
            {
                return;
            }
            if (target == null)
            {
                UnitMotion.Approach(_roster, unit, home, speed, 0.25f, deltaTime);
                if (unit.Move.sqrMagnitude < 0.2f)
                {
                    UnitMotion.Turn(unit, _heading, deltaTime);
                }
                return;
            }
            switch (unit.Kind)
            {
                case UnitKind.Crossbowman:
                    Shoot(unit, target, home, speed, deltaTime);
                    break;
                default:
                    Melee(unit, target, speed, deltaTime);
                    break;
            }
        }

        private void Tend(Unit unit, Vector2 home, float speed, float deltaTime)
        {
            var close = unit.Arriving ? null : _roster.Nearest(unit.Position, _aldeaShy, Team.Rust);
            if (close != null)
            {
                UnitMotion.Walk(_roster, unit, unit.Position - close.Position, speed * 0.85f, deltaTime, true);
                return;
            }
            UnitMotion.Approach(_roster, unit, home, speed, 0.25f, deltaTime);
            if (unit.Move.sqrMagnitude < 0.2f)
            {
                UnitMotion.Turn(unit, _heading, deltaTime);
            }
        }

        private void Think(Unit unit, Vector2 leash, float engage)
        {
            if (unit.Returning || unit.Arriving)
            {
                return;
            }
            switch (unit.Kind)
            {
                case UnitKind.Crossbowman:
                    unit.SetTarget(_roster.NearestLeashed(unit.Position, unit.Tuning.Reach, Team.Rust, leash, engage + _rangedReachBonus));
                    break;
                case UnitKind.Chaplain:
                    unit.SetTarget(_roster.NearestLeashed(unit.Position, _chaplainGuard, Team.Rust, leash, engage));
                    break;
                case UnitKind.Aldea:
                    unit.SetTarget(null);
                    break;
                default:
                    unit.SetTarget(_roster.NearestLeashed(unit.Position, engage + 2f, Team.Rust, leash, engage));
                    break;
            }
        }

        private void Melee(Unit unit, Unit target, float speed, float deltaTime)
        {
            var reach = unit.Tuning.Reach + unit.Radius + target.Radius;
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            if (distance > reach || unit.AttackCooldown > 0f)
            {
                UnitMotion.Approach(_roster, unit, target.Position, speed, reach * 0.8f, deltaTime);
                return;
            }
            unit.Skill = unit.Kind == UnitKind.Templar && unit.SkillCooldown <= 0f && (distance < _bashReach || _roster.CountAround(unit.Position, 2.2f, Team.Rust) >= 3) ? 1 : 0;
            StartWindup(unit, target);
        }

        private void Shoot(Unit unit, Unit target, Vector2 home, float speed, float deltaTime)
        {
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            var close = _roster.Nearest(unit.Position, _kiteDistance, Team.Rust);
            if (close != null)
            {
                UnitMotion.Walk(_roster, unit, unit.Position - close.Position, speed * 0.75f, deltaTime, false);
                UnitMotion.Turn(unit, offset, deltaTime);
            }
            else if (distance > unit.Tuning.Reach * 0.85f)
            {
                UnitMotion.Approach(_roster, unit, target.Position, speed, unit.Tuning.Reach * 0.7f, deltaTime);
            }
            else
            {
                UnitMotion.Approach(_roster, unit, home, speed * 0.6f, 0.4f, deltaTime);
                UnitMotion.Turn(unit, offset, deltaTime);
            }
            if (unit.AttackCooldown <= 0f && distance <= unit.Tuning.Reach)
            {
                unit.Skill = 0;
                StartWindup(unit, target);
            }
        }

        private bool HoldWall(Unit unit, float speed, float deltaTime)
        {
            var walls = _game != null ? _game.Walls : null;
            if (walls == null || (unit.Kind != UnitKind.Templar && unit.Kind != UnitKind.Aldeao) || unit.Arriving || !walls.HoldSpot(unit.Slot, out var spot, out var cyst))
            {
                return false;
            }
            if ((spot - unit.Position).sqrMagnitude > 0.36f)
            {
                UnitMotion.Approach(_roster, unit, spot, speed, 0.25f, deltaTime);
                return true;
            }
            UnitMotion.Brake(unit, deltaTime);
            UnitMotion.Turn(unit, cyst - unit.Position, deltaTime);
            if (walls.Pulsing && unit.AttackCooldown <= 0f)
            {
                unit.Skill = 0;
                unit.Action = UnitAction.Windup;
                unit.ActionTime = 0f;
                UnitMotion.FaceNow(unit, cyst);
                unit.Card.PlayAttack(new Vector3(unit.Facing.x, 0f, unit.Facing.y), unit.Tuning.Windup);
            }
            return true;
        }

        private void StartWindup(Unit unit, Unit target)
        {
            unit.Action = UnitAction.Windup;
            unit.ActionTime = 0f;
            UnitMotion.FaceNow(unit, target.Position);
            unit.Card.PlayAttack(new Vector3(unit.Facing.x, 0f, unit.Facing.y), unit.Tuning.Windup);
        }

        private void StepAction(Unit unit, float deltaTime)
        {
            unit.ActionTime += deltaTime;
            UnitMotion.Brake(unit, deltaTime);
            if (unit.Action == UnitAction.Recover)
            {
                if (unit.ActionTime >= 0.2f)
                {
                    unit.Action = UnitAction.Idle;
                }
                return;
            }
            var target = unit.HasTarget ? unit.Target : null;
            if (target != null)
            {
                UnitMotion.Turn(unit, target.Position - unit.Position, deltaTime);
            }
            if (unit.ActionTime < unit.Tuning.Windup)
            {
                return;
            }
            unit.Action = UnitAction.Recover;
            unit.ActionTime = 0f;
            unit.AttackCooldown = unit.Tuning.Cooldown;
            if (unit.Kind == UnitKind.Crossbowman)
            {
                if (target != null && !_projectiles.FireBolt(unit, target, unit.Tuning.Damage))
                {
                    unit.AttackCooldown = BoltRetry;
                }
                return;
            }
            var facing3 = new Vector3(unit.Facing.x, 0f, unit.Facing.y);
            if (unit.Skill == 1)
            {
                unit.SkillCooldown = _bashCooldown;
                var bashed = _combat.Sweep(unit, unit.Position, unit.Facing, _bashReach, _meleeArc + 10f, _bashDamage, _bashKnock, 0f, _bashStun, Team.Rust, false);
                _combat.Effect(VfxKind.Dust, unit.World + facing3 * 0.8f, facing3, 0.9f);
                if (bashed > 0)
                {
                    _combat.Sound(SfxKind.HitMetal, unit.World, 0.5f, 0.08f);
                }
                else
                {
                    _combat.Sound(SfxKind.Swing, unit.World, 0.25f, 0.07f);
                }
                return;
            }
            var peasant = unit.Kind == UnitKind.Aldeao;
            var hits = _combat.Sweep(unit, unit.Position, unit.Facing, unit.Tuning.Reach + 0.3f, _meleeArc, unit.Tuning.Damage, unit.Tuning.Knock, 0f, 0.15f, Team.Rust, false);
            hits += _game != null && _game.Walls != null ? _game.Walls.Strike(unit.Position, unit.Facing, unit.Tuning.Reach + 0.6f, _meleeArc, null, hits > 0) : 0;
            _combat.Effect(VfxKind.Slash, unit.World + Vector3.up * (unit.Card.Height * 0.5f) + facing3 * 0.7f, facing3, peasant ? 0.45f : 0.6f);
            if (hits == 0)
            {
                _combat.Sound(SfxKind.Swing, unit.World, peasant ? 0.2f : 0.25f, 0.07f);
            }
        }

        private void Heal(Unit healer, Unit commander, bool commanderDown, float deltaTime, bool spark, float radius, float perSecond, float sparkScale)
        {
            var order = _roster.Order;
            var radiusSqr = radius * radius;
            var amount = perSecond * deltaTime;
            for (var i = 0; i < order.Count; i++)
            {
                var unit = order[i];
                if (!unit.Alive || unit.Health >= unit.MaxHealth || (unit == commander && commanderDown))
                {
                    continue;
                }
                if ((unit.Position - healer.Position).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                unit.Health = Mathf.Min(unit.MaxHealth, unit.Health + amount);
                if (spark && unit.Health < unit.MaxHealth * 0.7f)
                {
                    _combat.Effect(VfxKind.GoldSparks, unit.Chest, Vector3.up, sparkScale);
                }
            }
        }

        private void Swing(Unit chaplain, float nightBlend, float now, float deltaTime)
        {
            var lantern = chaplain.Lantern;
            if (lantern == null)
            {
                return;
            }
            var held = chaplain.Card != null ? chaplain.Card.HeldProp : null;
            if (held != null)
            {
                lantern.transform.position = held.position;
            }
            else
            {
                var side = new Vector3(chaplain.Facing.x, 0f, chaplain.Facing.y) * 0.38f;
                var bob = Mathf.Sin(now * 2.6f + chaplain.Phase) * 0.07f + Mathf.Abs(Mathf.Sin(now * 5.2f + chaplain.Phase)) * Mathf.Min(1f, chaplain.Move.magnitude * 0.2f) * 0.08f;
                lantern.transform.position = chaplain.World + side + Vector3.up * (_lanternHeight + chaplain.Lift + bob);
            }
            var flicker = 1f + 0.06f * Mathf.Sin(now * 13.7f + chaplain.Phase) + 0.04f * Mathf.Sin(now * 23.1f);
            var target = _lanternIntensity * (1f + _lanternNightBoost * nightBlend) * flicker;
            lantern.intensity = Mathf.MoveTowards(lantern.intensity, target, deltaTime * 6f);
        }

        private void Burn(Unit chaplain, float deltaTime)
        {
            chaplain.BurnTimer -= deltaTime;
            if (chaplain.BurnTimer > 0f)
            {
                return;
            }
            chaplain.BurnTimer = _lanternBurnEvery;
            _game.BurnLantern(chaplain.Position, _lanternBurnRadius);
        }
    }
}
