using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class Combat
    {
        private const float InnerRadius = 0.75f;
        private const float MaxRadius = 0.9f;
        private const float JuggleBonus = 1.5f;
        private const float JugglePop = 5.5f;
        private const float RustLinger = 2.6f;
        private const float BodyLinger = 6f;
        private const float PropHeight = 0.8f;
        private const float KillFreeze = 0.05f;
        private const float BigKillFreeze = 0.09f;

        private readonly DemoContext _context;
        private readonly DemoGame _game;
        private readonly Roster _roster;
        private readonly ComboCounter _combo;
        private readonly int[] _hits = new int[160];
        private readonly Collider[] _colliders = new Collider[256];
        private readonly IHittable[] _struck = new IHittable[16];
        private readonly Unit[] _swept = new Unit[32];
        private readonly float[] _sfxReady;
        private int _sweptCount;

        public Combat(DemoContext context, DemoGame game, Roster roster, ComboCounter combo)
        {
            _context = context;
            _game = game;
            _roster = roster;
            _combo = combo;
            _sfxReady = new float[Enum.GetValues(typeof(SfxKind)).Length];
        }

        public static bool IsRust(UnitKind kind)
        {
            return kind == UnitKind.Enferrujado || kind == UnitKind.CaoDeFerro || kind == UnitKind.Bigorna || kind == UnitKind.Fundidor;
        }

        public static VfxKind HitVfx(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Commander:
                case UnitKind.Templar:
                case UnitKind.Bigorna:
                    return VfxKind.HitSpark;
                case UnitKind.Crossbowman:
                case UnitKind.Chaplain:
                case UnitKind.Wolf:
                case UnitKind.Aldeao:
                case UnitKind.Aldea:
                    return VfxKind.Blood;
                default:
                    return VfxKind.RustFlakes;
            }
        }

        public static SfxKind HitSfx(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Commander:
                case UnitKind.Templar:
                case UnitKind.Bigorna:
                    return SfxKind.HitMetal;
                case UnitKind.Crossbowman:
                case UnitKind.Chaplain:
                case UnitKind.Wolf:
                case UnitKind.Aldeao:
                case UnitKind.Aldea:
                case UnitKind.Faminto:
                    return SfxKind.HitFlesh;
                default:
                    return SfxKind.HitRust;
            }
        }

        public int SweptCount => _sweptCount;

        public Unit Swept(int index)
        {
            return _swept[index];
        }

        public int Sweep(Unit attacker, Vector2 origin, Vector2 facing, float reach, float arc, float damage, float knock, float lift, float stun, Team victims, bool player)
        {
            var area = new Arc2D(origin, facing, reach, arc, InnerRadius);
            var found = _roster.Hash.Query(origin, reach + MaxRadius, _hits);
            var units = _roster.HashUnits;
            var count = 0;
            ClearSwept();
            for (var i = 0; i < found; i++)
            {
                var unit = units[_hits[i]];
                if (unit == null || !unit.Alive || unit.Team != victims)
                {
                    continue;
                }
                var offset = unit.Position - origin;
                var distance = offset.magnitude;
                var probe = distance > unit.Radius ? origin + offset * ((distance - unit.Radius) / distance) : origin;
                if (!area.Contains(probe))
                {
                    continue;
                }
                var radial = distance > 0.001f ? offset / distance : facing;
                var push = radial + facing * 0.6f;
                push = push.sqrMagnitude > 0.0001f ? push.normalized : facing;
                if (Strike(unit, attacker, damage, push, knock, lift, stun, player))
                {
                    count++;
                    if (_sweptCount < _swept.Length)
                    {
                        _swept[_sweptCount++] = unit;
                    }
                }
            }
            return count;
        }

        public bool Strike(Unit target, Unit source, float damage, Vector2 direction, float knock, float lift, float stun, bool player)
        {
            if (!target.Alive || target.Invulnerable || target.Asleep || _game.Spared(target))
            {
                return false;
            }
            var now = Time.time;
            var wasAirborne = target.Airborne;
            if (player && wasAirborne)
            {
                damage *= JuggleBonus;
            }
            damage *= target.Tuning.Armor;
            target.Health -= damage;
            target.LastHurt = now;
            var heft = Mathf.Sqrt(Mathf.Max(0.25f, target.Mass));
            if (knock > 0f)
            {
                target.Knock += direction * (knock / heft);
            }
            if (lift > 0f)
            {
                Launch(target, lift / heft);
            }
            else if (player && wasAirborne && source != null && source.Kind == UnitKind.Wolf)
            {
                Launch(target, JugglePop);
            }
            if (stun > 0f)
            {
                Stagger(target, stun);
            }
            var hitDirection = new Vector3(direction.x, 0f, direction.y);
            target.Card.PlayHit(hitDirection, Mathf.Clamp(damage / 60f, 0.15f, 1f));
            Feedback(target, hitDirection, damage);
            if (player)
            {
                _combo.Hit(now);
            }
            if (target.Health <= 0f)
            {
                Kill(target, direction, knock + lift * 0.5f + 2f);
            }
            else if (target.Team == Team.Order)
            {
                _game.OrderHurt(target, damage);
            }
            return true;
        }

        public bool Evade(in ThreatArea area)
        {
            return _game.Dodged(area);
        }

        public void Burn(Unit target, float damage)
        {
            if (!target.Alive || target.Invulnerable || _game.Spared(target))
            {
                return;
            }
            damage *= target.Tuning.Armor;
            target.Health -= damage;
            target.LastHurt = Time.time;
            target.Card.PlayHit(Vector3.up, 0.12f);
            Effect(VfxKind.Embers, target.Chest, Vector3.up, 0.45f);
            Sound(SfxKind.Hurt, target.World, 0.35f, 0.25f);
            if (target.Health <= 0f)
            {
                Kill(target, target.Facing * -1f, 2f);
            }
            else
            {
                _game.OrderHurt(target, damage);
            }
        }

        public void Launch(Unit target, float speed)
        {
            if (speed > target.LiftSpeed)
            {
                target.LiftSpeed = speed;
            }
            if (target.Lift <= 0f)
            {
                target.Lift = 0.01f;
            }
            if (target.Action == UnitAction.Windup || target.Action == UnitAction.Lunge)
            {
                target.Action = UnitAction.Recover;
                target.ActionTime = 0f;
                target.Card.SetGlow(GamePalette.NoGlow);
                target.Card.CancelAttack();
            }
        }

        public void Stagger(Unit target, float seconds)
        {
            if (target.Kind == UnitKind.Bigorna && target.Action == UnitAction.Windup)
            {
                seconds *= 0.25f;
            }
            else if (target.Action == UnitAction.Windup || target.Action == UnitAction.Lunge)
            {
                target.Action = UnitAction.Recover;
                target.ActionTime = 0f;
                target.Card.SetGlow(GamePalette.NoGlow);
                target.Card.CancelAttack();
            }
            if (seconds > target.StunTimer)
            {
                target.StunTimer = seconds;
            }
        }

        public void Kill(Unit unit, Vector2 direction, float force)
        {
            if (!unit.Alive)
            {
                return;
            }
            if (unit.Kind == UnitKind.Commander || unit.Kind == UnitKind.Wolf)
            {
                unit.Health = 0f;
                _game.CommanderDowned(direction);
                return;
            }
            var shatter = IsRust(unit.Kind) || unit.Kind == UnitKind.Faminto;
            unit.Alive = false;
            unit.Shattered = shatter;
            unit.Move = Vector2.zero;
            unit.Action = UnitAction.Idle;
            unit.DeathTimer = shatter ? RustLinger : BodyLinger;
            var impulse = new Vector3(direction.x * force, Mathf.Max(2.5f, force * 0.45f) + Mathf.Max(0f, unit.LiftSpeed) * 0.5f, direction.y * force);
            unit.Card.SetGlow(GamePalette.NoGlow);
            unit.Card.PlayDeath(impulse, shatter);
            _roster.Dying.Add(unit);
            var vfx = _context.Vfx;
            if (vfx != null)
            {
                vfx.Play(VfxKind.DeathBurst, unit.Chest, new Vector3(direction.x, 0.4f, direction.y), unit.Radius * 2.4f);
            }
            if (unit.Kind == UnitKind.Bigorna)
            {
                Sound(SfxKind.Break, unit.World, 1f, 0.05f);
                if (_context.CameraRig != null)
                {
                    _context.CameraRig.AddTrauma(0.25f);
                }
            }
            if (_context.HitStop != null && (unit.Kind == UnitKind.Bigorna || unit.Kind == UnitKind.Fundidor))
            {
                _context.HitStop.Freeze(unit.Kind == UnitKind.Bigorna ? BigKillFreeze : KillFreeze);
            }
            Sound(SfxKind.Kill, unit.World, shatter ? 0.55f : 0.8f, 0.035f);
            if (unit.Team == Team.Rust)
            {
                _game.EnemyKilled(unit);
            }
            else
            {
                _game.AllyKilled(unit);
            }
        }

        public int HitProps(Vector2 origin, Vector2 facing, float reach, float arc, float damage, float force, Team from)
        {
            var center = new Vector3(origin.x + facing.x * reach * 0.5f, PropHeight, origin.y + facing.y * reach * 0.5f);
            var found = Physics.OverlapSphereNonAlloc(center, reach * 0.8f, _colliders, Physics.AllLayers, QueryTriggerInteraction.Collide);
            var cosHalf = Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad);
            var struck = 0;
            var counted = 0;
            for (var i = 0; i < found && struck < _struck.Length; i++)
            {
                var collider = _colliders[i];
                if (!Hittables.TryGet(collider, out var hittable) || AlreadyStruck(hittable, struck))
                {
                    continue;
                }
                var bounds = collider.bounds;
                var middle = bounds.center;
                var flat = new Vector2(middle.x - origin.x, middle.z - origin.y);
                var distance = flat.magnitude;
                var extent = Mathf.Max(bounds.extents.x, bounds.extents.z);
                if (distance - extent > reach)
                {
                    continue;
                }
                if (distance > extent + 0.4f && Vector2.Dot(flat / distance, facing) < cosHalf)
                {
                    continue;
                }
                var direction = distance > 0.001f ? flat / distance : facing;
                var info = new HitInfo
                {
                    Point = bounds.ClosestPoint(new Vector3(origin.x, PropHeight, origin.y)),
                    Direction = new Vector3(direction.x, 0.35f, direction.y).normalized,
                    Damage = damage,
                    Force = force,
                    From = from
                };
                hittable.TakeHit(in info);
                _struck[struck++] = hittable;
                if (!(hittable is CardPiece))
                {
                    counted++;
                }
            }
            for (var i = 0; i < struck; i++)
            {
                _struck[i] = null;
            }
            return counted;
        }

        public void Sound(SfxKind kind, Vector3 position, float volume, float gap)
        {
            var audio = _context.Audio;
            if (audio == null)
            {
                return;
            }
            var now = Time.unscaledTime;
            var slot = (int)kind;
            if (now < _sfxReady[slot])
            {
                return;
            }
            _sfxReady[slot] = now + gap;
            audio.Play(kind, position, volume);
        }

        public void Effect(VfxKind kind, Vector3 position, Vector3 direction, float scale)
        {
            var vfx = _context.Vfx;
            if (vfx != null)
            {
                vfx.Play(kind, position, direction, scale);
            }
        }

        private void Feedback(Unit target, Vector3 direction, float damage)
        {
            var scale = Mathf.Clamp(0.55f + damage / 55f, 0.55f, 1.7f);
            var point = target.Chest - direction * (target.Radius * 0.6f);
            Effect(HitVfx(target.Kind), point, direction, scale);
            if (target.Kind == UnitKind.Bigorna)
            {
                Effect(VfxKind.RustFlakes, point, direction, scale * 0.7f);
            }
            var loud = target.Team == Team.Order ? 0.55f : Mathf.Clamp(0.35f + damage / 90f, 0.35f, 0.9f);
            Sound(HitSfx(target.Kind), target.World, loud, 0.03f);
        }

        private void ClearSwept()
        {
            for (var i = 0; i < _sweptCount; i++)
            {
                _swept[i] = null;
            }
            _sweptCount = 0;
        }

        private bool AlreadyStruck(IHittable hittable, int count)
        {
            for (var i = 0; i < count; i++)
            {
                if (ReferenceEquals(_struck[i], hittable))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
