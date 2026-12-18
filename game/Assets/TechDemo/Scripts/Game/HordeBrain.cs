using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class HordeBrain : MonoBehaviour
    {
        [SerializeField] private UnitTuning _enferrujado = new UnitTuning(30f, 2.6f, 0.36f, 1f, 8f, 0.95f, 0.38f, 1.2f, 2.5f, 1f, 1);
        [SerializeField] private UnitTuning _cao = new UnitTuning(25f, 5.5f, 0.34f, 0.7f, 6f, 0.9f, 0.6f, 1.7f, 2f, 1f, 1);
        [SerializeField] private UnitTuning _bigorna = new UnitTuning(300f, 1.8f, 0.8f, 6f, 22f, 2.3f, 0.8f, 3.2f, 10f, 1f, 6);
        [SerializeField] private UnitTuning _fundidor = new UnitTuning(60f, 2.4f, 0.4f, 1.1f, 12f, 14f, 0.55f, 3.4f, 3.5f, 1f, 2);
        [SerializeField] private UnitTuning _faminto = new UnitTuning(20f, 1.4f, 0.34f, 0.8f, 6f, 3f, 0.42f, 2.2f, 1.6f, 1f, 1);
        [SerializeField] private float _rustBoost = 0.3f;
        [SerializeField] private float _footingShare = 1f;
        [SerializeField] private float _nightBoost = 0.1f;
        [SerializeField] private float _thinkEvery = 0.3f;
        [SerializeField] private float _crowdSpread = 0.9f;
        [SerializeField] private float _recover = 0.3f;
        [SerializeField] private float _lungeRange = 3.6f;
        [SerializeField] private float _lungeSpeed = 11f;
        [SerializeField] private float _lungeSeconds = 0.28f;
        [SerializeField] private float _lungeHop = 3.2f;
        [SerializeField] private float _lungeContact = 0.35f;
        [SerializeField] private float _lungeLead = 0.2f;
        [SerializeField] private float _famintoLungeDistance = 2.6f;
        [SerializeField] private float _famintoLungeSeconds = 0.34f;
        [SerializeField] private float _famintoHop = 1.6f;
        [SerializeField] private float _famintoFlare = 0.35f;
        [SerializeField] private float _flankOffset = 1.6f;
        [SerializeField] private float _slamRadius = 2.9f;
        [SerializeField] private float _slamForward = 0.6f;
        [SerializeField] private float _slamLift = 8f;
        [SerializeField] private float _slamStun = 0.5f;
        [SerializeField] private float _slamShockwave = 10f;
        [SerializeField] private float _keepNear = 9f;
        [SerializeField] private float _keepFar = 12f;
        [SerializeField] private float _slagFlightMin = 0.85f;
        [SerializeField] private float _slagFlightMax = 1.3f;
        [SerializeField] private float _slagSpread = 1.2f;
        [SerializeField] private float _slagLead = 0.7f;
        [SerializeField] private float _fearSpeed = 1.2f;
        [SerializeField] private float _wanderAggro = 8f;
        [SerializeField] private float _wanderHurtAggro = 16f;
        [SerializeField] private float _wanderLeash = 16f;
        [SerializeField] private float _homeLeash = 24f;
        [SerializeField] private float _wanderRadius = 4.5f;
        [SerializeField] private float _wanderShare = 0.45f;
        [SerializeField] private float _wanderMinSeconds = 3f;
        [SerializeField] private float _wanderMaxSeconds = 7.5f;
        [SerializeField] private float _dozeShare = 0.3f;
        [SerializeField] private float _dozeRadius = 2.5f;

        private DemoContext _context;
        private Roster _roster;
        private Combat _combat;
        private Projectiles _projectiles;
        private ThreatMarks _threats;
        private SeededRandom _random;
        private int _frame;

        public UnitTuning Faminto => _faminto;

        public int HeraldLobs { get; private set; }

        public void Setup(DemoContext context, Roster roster, Combat combat, Projectiles projectiles, ThreatMarks threats, SeededRandom random)
        {
            _context = context;
            _roster = roster;
            _combat = combat;
            _projectiles = projectiles;
            _threats = threats;
            _random = random;
        }

        public UnitTuning TuningOf(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.CaoDeFerro:
                    return _cao;
                case UnitKind.Bigorna:
                    return _bigorna;
                case UnitKind.Fundidor:
                    return _fundidor;
                case UnitKind.Faminto:
                    return _faminto;
                default:
                    return _enferrujado;
            }
        }

        public Unit Spawn(UnitKind kind, Vector2 position, Vector2 facing)
        {
            var unit = _roster.Spawn(kind, Team.Rust, TuningOf(kind), position);
            unit.Speed = unit.Tuning.Speed * _random.Range(0.88f, 1.12f);
            unit.Offset = _random.InsideUnitCircle() * _crowdSpread;
            unit.ThinkTimer = _random.Range(0f, _thinkEvery);
            unit.AttackCooldown = _random.Range(0.2f, 1f);
            unit.Facing = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.down;
            unit.Lift = 0.01f;
            unit.LiftSpeed = _random.Range(3.5f, 5.5f);
            unit.Quiet = true;
            unit.Card.SetGlow(GamePalette.NoGlow);
            return unit;
        }

        public Unit SpawnWanderer(UnitKind kind, Vector2 position, int region)
        {
            var unit = _roster.Spawn(kind, Team.Rust, TuningOf(kind), position);
            unit.Speed = unit.Tuning.Speed * _random.Range(0.85f, 1.15f);
            unit.Offset = _random.InsideUnitCircle() * _crowdSpread;
            unit.ThinkTimer = _random.Range(0f, _thinkEvery);
            unit.AttackCooldown = _random.Range(0.5f, 1.5f);
            unit.Facing = _random.Value() < 0.5f ? Vector2.left : Vector2.right;
            unit.Wander = true;
            unit.Region = region;
            unit.Home = unit.Position;
            unit.AimPoint = unit.Position;
            unit.WanderTimer = _random.Range(0f, _wanderMaxSeconds);
            unit.Card.SetGlow(GamePalette.NoGlow);
            return unit;
        }

        public void Raise(Unit unit, Vector2 position, int region, Vector2 toward, float seconds)
        {
            _roster.Enlist(unit, UnitKind.Faminto, Team.Rust, _faminto, position);
            unit.Speed = unit.Tuning.Speed * _random.Range(0.95f, 1.2f);
            unit.Offset = _random.InsideUnitCircle() * _crowdSpread;
            unit.ThinkTimer = 0f;
            unit.AttackCooldown = seconds + _random.Range(0.2f, 0.6f);
            unit.StunTimer = seconds;
            unit.Region = region;
            var facing = toward - position;
            unit.Facing = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.right;
            unit.Card.SetGlow(GamePalette.NoGlow);
            unit.Card.PlayRise(seconds);
        }

        public void Tick(float deltaTime, Unit commander, bool commanderDown, bool night, int awakeMin, int awakeMax)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            _frame++;
            var now = Time.time;
            var horde = _roster.Horde;
            var order = _roster.Order;
            var rust = _context.Rust;
            var boost = night ? 1f + _nightBoost : 1f;
            for (var i = 0; i < horde.Count; i++)
            {
                var unit = horde[i];
                if (!unit.Alive)
                {
                    continue;
                }
                var asleep = unit.Region < awakeMin || unit.Region > awakeMax;
                if (asleep != unit.Asleep)
                {
                    unit.Asleep = asleep;
                    if (asleep)
                    {
                        Settle(unit);
                    }
                }
                if (asleep)
                {
                    if (unit.StunTimer > 0f || unit.Airborne)
                    {
                        unit.StunTimer -= deltaTime;
                        UnitMotion.Brake(unit, deltaTime);
                        continue;
                    }
                    Shamble(unit, unit.Speed * _dozeShare, _dozeRadius, deltaTime);
                    continue;
                }
                if (unit.Action == UnitAction.Windup)
                {
                    Warn(unit);
                }
                if (rust != null && ((unit.Id + _frame) & 3) == 0)
                {
                    unit.RustFactor = Mathf.Clamp01(rust.RustAt(unit.World));
                }
                unit.AttackCooldown -= deltaTime;
                unit.StunTimer -= deltaTime;
                unit.FearTimer -= deltaTime;
                unit.ThinkTimer -= deltaTime;
                if (unit.ThinkTimer <= 0f)
                {
                    unit.ThinkTimer = _thinkEvery;
                    unit.SetTarget(unit.Wander ? Notice(unit, order, commander, commanderDown, now) : Choose(unit, order, commander, commanderDown));
                }
                if (unit.Action == UnitAction.Lunge)
                {
                    StepLunge(unit, order, deltaTime);
                    continue;
                }
                if (unit.StunTimer > 0f || unit.Airborne)
                {
                    UnitMotion.Brake(unit, deltaTime);
                    continue;
                }
                var speed = unit.Speed * (1f + _rustBoost * unit.RustFactor) * boost * FootingMath.Share(unit.Footing, _footingShare);
                if (unit.FearTimer > 0f)
                {
                    Flee(unit, commander, speed, deltaTime);
                    continue;
                }
                var target = unit.HasTarget ? unit.Target : null;
                if (target == null)
                {
                    if (unit.Action == UnitAction.Windup)
                    {
                        Settle(unit);
                    }
                    if (unit.Wander)
                    {
                        Shamble(unit, unit.Speed * _wanderShare, _wanderRadius, deltaTime);
                    }
                    else
                    {
                        UnitMotion.Approach(_roster, unit, commander.Position + unit.Offset * 3f, speed * 0.6f, 2f, deltaTime);
                    }
                    continue;
                }
                switch (unit.Kind)
                {
                    case UnitKind.CaoDeFerro:
                        Hound(unit, target, speed, deltaTime);
                        break;
                    case UnitKind.Bigorna:
                        Brute(unit, target, commander, speed, deltaTime);
                        break;
                    case UnitKind.Fundidor:
                        Smelter(unit, AimAt(unit, target, commander, commanderDown), speed, deltaTime);
                        break;
                    case UnitKind.Faminto:
                        Starved(unit, target, speed, deltaTime);
                        break;
                    default:
                        Miner(unit, target, speed, deltaTime);
                        break;
                }
            }
        }

        internal static Vector2 SlagAim(bool herald, Vector2 target, Vector2 move, float lead, Vector2 scatter)
        {
            return herald ? target : target + move * lead + scatter;
        }

        internal static Unit AimAt(Unit unit, Unit target, Unit commander, bool commanderDown)
        {
            return unit.Herald && commander != null && commander.Alive && !commanderDown ? commander : target;
        }

        private static Unit Choose(Unit unit, List<Unit> order, Unit commander, bool commanderDown)
        {
            Unit best = null;
            var bestSqr = float.MaxValue;
            for (var i = 0; i < order.Count; i++)
            {
                var candidate = order[i];
                if (!candidate.Alive || (candidate == commander && commanderDown))
                {
                    continue;
                }
                var sqr = (candidate.Position - unit.Position).sqrMagnitude;
                if (candidate == commander)
                {
                    sqr *= 0.8f;
                }
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }
            return best;
        }

        private Unit Notice(Unit unit, List<Unit> order, Unit commander, bool commanderDown, float now)
        {
            if (!WanderLeash.MayChase(unit.Position, unit.Home, _homeLeash))
            {
                return null;
            }
            var current = unit.HasTarget ? unit.Target : null;
            if (current != null && !(current == commander && commanderDown) && WanderLeash.KeepsTarget(unit.Position, unit.Home, current.Position, _wanderLeash, _homeLeash))
            {
                return current;
            }
            var radius = now - unit.LastHurt < 1.5f ? _wanderHurtAggro : _wanderAggro;
            Unit best = null;
            var bestSqr = radius * radius;
            for (var i = 0; i < order.Count; i++)
            {
                var candidate = order[i];
                if (!candidate.Alive || (candidate == commander && commanderDown))
                {
                    continue;
                }
                var sqr = (candidate.Position - unit.Position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }
            if (best != null && current == null)
            {
                _combat.Sound(SfxKind.Groan, unit.World, 0.28f, 0.9f);
            }
            return best;
        }

        private void Shamble(Unit unit, float speed, float radius, float deltaTime)
        {
            unit.WanderTimer -= deltaTime;
            if (unit.WanderTimer <= 0f)
            {
                unit.WanderTimer = _random.Range(_wanderMinSeconds, _wanderMaxSeconds);
                var point = unit.Home + _random.InsideUnitCircle() * radius;
                unit.AimPoint = _roster.ClampSide(point, unit.Position.y, unit.Radius);
            }
            UnitMotion.Approach(_roster, unit, unit.AimPoint, speed, 0.4f, deltaTime);
        }

        private Vector2 ApproachPoint(Unit unit, Unit target)
        {
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            var spread = Mathf.Clamp01((distance - 3f) / 8f);
            return target.Position + unit.Offset * (spread * 2.5f);
        }

        private void Starved(Unit unit, Unit target, float speed, float deltaTime)
        {
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            switch (unit.Action)
            {
                case UnitAction.Windup:
                    unit.ActionTime += deltaTime;
                    UnitMotion.Brake(unit, deltaTime);
                    UnitMotion.Turn(unit, offset, deltaTime);
                    if (unit.ActionTime >= unit.Tuning.Windup)
                    {
                        var aim = target.Position + target.Move * 0.15f - unit.Position;
                        unit.Heading = aim.sqrMagnitude > 0.0001f ? aim.normalized : unit.Facing;
                        unit.Facing = unit.Heading;
                        unit.Action = UnitAction.Lunge;
                        unit.ActionTime = 0f;
                        unit.Skill = 0;
                        unit.Lift = 0.01f;
                        unit.LiftSpeed = _famintoHop;
                        unit.Quiet = true;
                        unit.Card.SetGlow(GamePalette.NoGlow);
                        unit.Card.PlayAttack(new Vector3(unit.Heading.x, 0f, unit.Heading.y), _famintoLungeSeconds * 0.5f);
                    }
                    return;
                case UnitAction.Recover:
                    Recover(unit, deltaTime);
                    return;
            }
            if (distance <= unit.Tuning.Reach && unit.AttackCooldown <= 0f)
            {
                unit.Action = UnitAction.Windup;
                unit.ActionTime = 0f;
                UnitMotion.FaceNow(unit, target.Position);
                unit.Card.SetGlow(GamePalette.Ember * _famintoFlare);
                return;
            }
            UnitMotion.Approach(_roster, unit, ApproachPoint(unit, target), speed, unit.Radius + target.Radius + 0.4f, deltaTime);
        }

        private void Miner(Unit unit, Unit target, float speed, float deltaTime)
        {
            var reach = unit.Tuning.Reach + unit.Radius + target.Radius;
            var distance = (target.Position - unit.Position).magnitude;
            switch (unit.Action)
            {
                case UnitAction.Windup:
                    unit.ActionTime += deltaTime;
                    UnitMotion.Brake(unit, deltaTime);
                    UnitMotion.Turn(unit, target.Position - unit.Position, deltaTime);
                    if (unit.ActionTime >= unit.Tuning.Windup)
                    {
                        EndWindup(unit);
                        if (distance <= reach + 0.45f)
                        {
                            HitTarget(unit, target, unit.Tuning.Damage, unit.Tuning.Knock, 0f, 0.05f);
                        }
                    }
                    return;
                case UnitAction.Recover:
                    Recover(unit, deltaTime);
                    return;
            }
            if (distance <= reach && unit.AttackCooldown <= 0f)
            {
                StartWindup(unit, target, false);
                return;
            }
            UnitMotion.Approach(_roster, unit, ApproachPoint(unit, target), speed, reach * 0.8f, deltaTime);
        }

        private void Hound(Unit unit, Unit target, float speed, float deltaTime)
        {
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            switch (unit.Action)
            {
                case UnitAction.Windup:
                    unit.ActionTime += deltaTime;
                    UnitMotion.Brake(unit, deltaTime);
                    if (unit.ActionTime >= unit.Tuning.Windup)
                    {
                        unit.Facing = unit.Heading;
                        unit.Action = UnitAction.Lunge;
                        unit.ActionTime = 0f;
                        unit.Skill = _combat.Evade(LungeArea(unit, unit.Heading)) ? 1 : 0;
                        unit.Lift = 0.01f;
                        unit.LiftSpeed = _lungeHop;
                        unit.Quiet = true;
                        unit.Card.PlayAttack(new Vector3(unit.Heading.x, 0f, unit.Heading.y), _lungeSeconds * 0.5f);
                    }
                    return;
                case UnitAction.Recover:
                    Recover(unit, deltaTime);
                    return;
            }
            if (distance <= _lungeRange && unit.AttackCooldown <= 0f)
            {
                unit.Action = UnitAction.Windup;
                unit.ActionTime = 0f;
                unit.Heading = AimMath.Lead(unit.Position, target.Position, target.Move, _lungeLead, unit.Facing);
                unit.Facing = unit.Heading;
                return;
            }
            var point = ApproachPoint(unit, target);
            if (distance > _lungeRange + 1f)
            {
                var side = (unit.Id & 1) == 0 ? 1f : -1f;
                var across = new Vector2(-offset.y, offset.x) / Mathf.Max(0.001f, distance);
                point += across * (_flankOffset * side * Mathf.Clamp01((distance - _lungeRange) / 6f));
            }
            UnitMotion.Approach(_roster, unit, point, speed, _lungeRange * 0.6f, deltaTime);
        }

        private void StepLunge(Unit unit, List<Unit> order, float deltaTime)
        {
            var faminto = unit.Kind == UnitKind.Faminto;
            var seconds = faminto ? _famintoLungeSeconds : _lungeSeconds;
            var lungeSpeed = faminto ? _famintoLungeDistance / Mathf.Max(0.05f, _famintoLungeSeconds) : _lungeSpeed;
            unit.ActionTime += deltaTime;
            unit.Move = unit.Heading * (unit.Skill == 0 ? lungeSpeed : lungeSpeed * 0.3f);
            if (unit.Skill == 0)
            {
                for (var i = 0; i < order.Count; i++)
                {
                    var other = order[i];
                    if (!other.Alive || other.Invulnerable)
                    {
                        continue;
                    }
                    var reach = unit.Radius + other.Radius + _lungeContact;
                    if ((other.Position - unit.Position).sqrMagnitude > reach * reach)
                    {
                        continue;
                    }
                    unit.Skill = 1;
                    unit.Card.LandStrike();
                    HitTarget(unit, other, unit.Tuning.Damage, unit.Tuning.Knock, 0f, 0.1f);
                    unit.Move *= 0.3f;
                    break;
                }
            }
            if (unit.ActionTime < seconds)
            {
                return;
            }
            unit.Action = UnitAction.Recover;
            unit.ActionTime = 0f;
            unit.AttackCooldown = unit.Tuning.Cooldown;
        }

        private void Brute(Unit unit, Unit target, Unit commander, float speed, float deltaTime)
        {
            var reach = unit.Tuning.Reach + unit.Radius + target.Radius;
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            switch (unit.Action)
            {
                case UnitAction.Windup:
                    unit.ActionTime += deltaTime;
                    UnitMotion.Brake(unit, deltaTime);
                    UnitMotion.Turn(unit, offset, deltaTime * 0.5f);
                    var charge = Mathf.Clamp01(unit.ActionTime / unit.Tuning.Windup);
                    unit.Card.SetGlow(GamePalette.Telegraph * (0.4f + 2.2f * charge * charge));
                    if (unit.ActionTime >= unit.Tuning.Windup)
                    {
                        EndWindup(unit);
                        unit.Card.SetGlow(GamePalette.NoGlow);
                        Slam(unit, commander);
                    }
                    return;
                case UnitAction.Recover:
                    Recover(unit, deltaTime);
                    return;
            }
            if (distance <= reach && unit.AttackCooldown <= 0f)
            {
                StartWindup(unit, target, true);
                _combat.Sound(SfxKind.Groan, unit.World, 0.45f, 0.4f);
                return;
            }
            UnitMotion.Approach(_roster, unit, ApproachPoint(unit, target), speed, reach * 0.75f, deltaTime);
        }

        private void Warn(Unit unit)
        {
            var fill = ThreatArea.Fill(unit.ActionTime, unit.Tuning.Windup);
            switch (unit.Kind)
            {
                case UnitKind.Bigorna:
                    _threats.Add(ThreatArea.Disc(SlamCenter(unit), _slamRadius), fill);
                    break;
                case UnitKind.CaoDeFerro:
                    _threats.Add(LungeArea(unit, unit.Heading), fill);
                    break;
            }
        }

        private Vector2 SlamCenter(Unit unit)
        {
            return unit.Position + unit.Facing * (unit.Radius + _slamForward);
        }

        private ThreatArea LungeArea(Unit unit, Vector2 heading)
        {
            var contact = unit.Radius + _lungeContact;
            return ThreatArea.Lane(unit.Position, heading, _lungeSpeed * _lungeSeconds + contact, contact);
        }

        private void Slam(Unit unit, Unit commander)
        {
            var center = SlamCenter(unit);
            var center3 = new Vector3(center.x, 0f, center.y);
            _combat.Evade(ThreatArea.Disc(center, _slamRadius));
            var order = _roster.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var other = order[i];
                if (!other.Alive)
                {
                    continue;
                }
                var offset = other.Position - center;
                var distance = offset.magnitude;
                var reach = _slamRadius + other.Radius;
                if (distance > reach)
                {
                    continue;
                }
                var direction = distance > 0.001f ? offset / distance : unit.Facing;
                var falloff = 1f - 0.4f * distance / reach;
                _combat.Strike(other, unit, unit.Tuning.Damage * falloff, direction, unit.Tuning.Knock * falloff, _slamLift * falloff, _slamStun, false);
            }
            _combat.Effect(VfxKind.Dust, center3, Vector3.up, 2.6f);
            _combat.Effect(VfxKind.RustFlakes, center3 + Vector3.up * 0.3f, Vector3.up, 1.4f);
            _combat.Sound(SfxKind.Break, center3, 0.9f, 0.08f);
            if (_context.Arena != null)
            {
                _context.Arena.Shockwave(center3, _slamRadius + 0.8f, _slamShockwave);
            }
            var near = (commander.Position - center).magnitude;
            if (near < 12f && _context.CameraRig != null)
            {
                _context.CameraRig.AddTrauma(0.38f * (1f - near / 12f));
            }
        }

        private void Smelter(Unit unit, Unit target, float speed, float deltaTime)
        {
            var offset = target.Position - unit.Position;
            var distance = offset.magnitude;
            switch (unit.Action)
            {
                case UnitAction.Windup:
                    unit.ActionTime += deltaTime;
                    UnitMotion.Brake(unit, deltaTime);
                    UnitMotion.Turn(unit, offset, deltaTime);
                    var heat = Mathf.Clamp01(unit.ActionTime / unit.Tuning.Windup);
                    unit.Card.SetGlow(GamePalette.Ember * (0.3f + 1.4f * heat));
                    if (unit.ActionTime >= unit.Tuning.Windup)
                    {
                        EndWindup(unit);
                        unit.Card.SetGlow(GamePalette.NoGlow);
                        Lob(unit, target, distance);
                    }
                    return;
                case UnitAction.Recover:
                    Recover(unit, deltaTime);
                    return;
            }
            if (distance <= unit.Tuning.Reach && unit.AttackCooldown <= 0f && distance > 2f)
            {
                StartWindup(unit, target, false);
                return;
            }
            if (distance < _keepNear)
            {
                UnitMotion.Walk(_roster, unit, -offset, speed, deltaTime, false);
                UnitMotion.Turn(unit, offset, deltaTime);
            }
            else if (distance > _keepFar)
            {
                UnitMotion.Approach(_roster, unit, ApproachPoint(unit, target), speed, _keepFar - 0.5f, deltaTime);
            }
            else
            {
                var side = (unit.Id & 1) == 0 ? 1f : -1f;
                UnitMotion.Walk(_roster, unit, new Vector2(-offset.y, offset.x) * side, speed * 0.35f, deltaTime, false);
                UnitMotion.Turn(unit, offset, deltaTime);
            }
        }

        private void Lob(Unit unit, Unit target, float distance)
        {
            var flight = Mathf.Lerp(_slagFlightMin, _slagFlightMax, Mathf.Clamp01(distance / unit.Tuning.Reach));
            var aim = SlagAim(unit.Herald, target.Position, target.Move, flight * _slagLead, _random.InsideUnitCircle() * _slagSpread);
            aim = _roster.ClampSide(aim, unit.Position.y, 0f);
            var facing3 = new Vector3(unit.Facing.x, 0f, unit.Facing.y);
            var from = unit.World + Vector3.up * (unit.Card.Height * 0.75f + unit.Lift) + facing3 * 0.3f;
            if (_projectiles.LobSlag(from, new Vector3(aim.x, 0f, aim.y), flight) && unit.Herald)
            {
                HeraldLobs++;
            }
            unit.Herald = false;
            _combat.Effect(VfxKind.Embers, from, facing3 + Vector3.up, 0.5f);
            _combat.Sound(SfxKind.Swing, unit.World, 0.35f, 0.1f);
        }

        private void Flee(Unit unit, Unit commander, float speed, float deltaTime)
        {
            if (unit.Action == UnitAction.Windup)
            {
                Settle(unit);
            }
            var away = unit.Position - commander.Position;
            UnitMotion.Walk(_roster, unit, away, speed * _fearSpeed, deltaTime, true);
        }

        private void Settle(Unit unit)
        {
            if (unit.Action == UnitAction.Windup || unit.Action == UnitAction.Lunge)
            {
                unit.Action = UnitAction.Recover;
                unit.ActionTime = 0f;
                unit.AttackCooldown = Mathf.Max(unit.AttackCooldown, unit.Tuning.Cooldown * 0.5f);
            }
            unit.SetTarget(null);
            unit.Card.SetGlow(GamePalette.NoGlow);
        }

        private void StartWindup(Unit unit, Unit target, bool heavy)
        {
            unit.Action = UnitAction.Windup;
            unit.ActionTime = 0f;
            UnitMotion.FaceNow(unit, target.Position);
            unit.Card.PlayAttack(new Vector3(unit.Facing.x, 0f, unit.Facing.y), unit.Tuning.Windup);
            if (heavy)
            {
                unit.Card.SetGlow(GamePalette.Telegraph * 0.4f);
            }
        }

        private void EndWindup(Unit unit)
        {
            unit.Action = UnitAction.Recover;
            unit.ActionTime = 0f;
            unit.AttackCooldown = unit.Tuning.Cooldown;
        }

        private void Recover(Unit unit, float deltaTime)
        {
            unit.ActionTime += deltaTime;
            UnitMotion.Brake(unit, deltaTime);
            if (unit.ActionTime >= _recover)
            {
                unit.Action = UnitAction.Idle;
            }
        }

        private void HitTarget(Unit unit, Unit target, float damage, float knock, float lift, float stun)
        {
            var offset = target.Position - unit.Position;
            var direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : unit.Facing;
            _combat.Strike(target, unit, damage, direction, knock, lift, stun, false);
        }
    }
}
