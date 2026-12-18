using UnityEngine;

namespace TechDemo
{
    internal sealed class Autopilot
    {
        private const float ThinkEvery = 0.12f;
        private const float CrowdRadius = 2.8f;
        private const int SurroundedCount = 6;
        private const int HowlCount = 5;
        private const float LowHealth = 0.3f;
        private const float SafeHealth = 0.6f;
        private const float EngageRadius = 4.5f;
        private const float WaitEngageRadius = 9f;
        private const float StrikeSlack = 0.4f;
        private const float StuckSeconds = 1.6f;
        private const float RestRadius = 6f;
        private const float MusterSeconds = 6f;
        private const float HoldGap = 4.5f;
        private const float LingerGap = 7f;
        private const float SeamGap = 4f;
        private const float WallGap = 3.5f;
        private const float OffSideGrace = 5f;
        private const float SurvivorDetour = 30f;
        private const float WatchRadius = 3f;
        private const float WatchDegrees = 72f;
        private const float DodgeAtFill = 0.8f;

        private readonly Roster _roster;
        private readonly DemoGame _game;
        private Vector2 _move;
        private Vector2 _lastPosition;
        private float _thinkTimer;
        private float _now;
        private float _stuckTimer;
        private float _wanderUntil;
        private float _wanderAngle;
        private float _musterUntil = -1f;
        private float _offSideSince = -1f;
        private Vector2 _musterPoint;
        private bool _attack;
        private bool _dash;
        private bool _howl;
        private bool _retreat;

        public Autopilot(Roster roster, DemoGame game)
        {
            _roster = roster;
            _game = game;
        }

        public void Drive(GameInput input, CommanderControl commander, float deltaTime, float now)
        {
            var toggle = input.ToggleNight;
            input.Clear();
            input.ToggleNight = toggle;
            if (commander.IsDown || deltaTime <= 0f)
            {
                return;
            }
            _thinkTimer -= deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = ThinkEvery;
                Think(commander, now);
            }
            Evade(commander);
            input.Move = _move;
            input.Attack = _attack;
            input.Dash = _dash;
            input.Howl = _howl;
            _dash = false;
            _howl = false;
        }

        private void Evade(CommanderControl commander)
        {
            var threats = _game.Threats;
            var self = commander.Unit;
            if (threats == null || commander.IsDashing || commander.DashLeft > 0f)
            {
                return;
            }
            if (!threats.Threatened(self.Position, self.Radius, DodgeAtFill, out var away))
            {
                return;
            }
            _move = _roster.Steer(self.Position, away, self.Radius);
            _dash = true;
        }

        private void Think(CommanderControl commander, float now)
        {
            _now = now;
            var self = commander.Unit;
            var position = self.Position;
            if (_musterUntil < 0f)
            {
                _musterUntil = now + MusterSeconds;
                _musterPoint = MusterPoint(position);
            }
            var reach = commander.Reach;
            TrackStuck(position, now);
            _attack = false;
            var health = self.Health / Mathf.Max(1f, self.MaxHealth);
            if (health < LowHealth)
            {
                _retreat = true;
            }
            else if (health > SafeHealth)
            {
                _retreat = false;
            }
            var around = _roster.CountAround(position, CrowdRadius, Team.Rust);
            if (around >= SurroundedCount && commander.DashLeft <= 0f && !commander.IsDashing)
            {
                var away = position - Centroid(position, CrowdRadius + 1.5f);
                _move = away.sqrMagnitude > 0.01f ? away.normalized : -self.Facing;
                _move = _roster.Steer(position, _move, self.Radius);
                _dash = true;
                return;
            }
            if (commander.IsWolf && around >= HowlCount && commander.HowlLeft <= 0f)
            {
                _howl = true;
            }
            var nearest = _roster.Nearest(position, 40f, Team.Rust);
            var nearestDistance = nearest != null ? (nearest.Position - position).magnitude : float.MaxValue;
            if (nearest != null && nearestDistance <= reach + nearest.Radius + 0.2f)
            {
                _attack = true;
                _move = (nearest.Position - position).normalized * 0.35f;
                return;
            }
            if (WatchRelease(position, self.Radius))
            {
                return;
            }
            if (_retreat)
            {
                Head(position, _game.RallyPoint, self.Radius, 1.5f);
                return;
            }
            if (now < _musterUntil)
            {
                Head(position, _musterPoint, self.Radius, 0.6f);
                return;
            }
            if (_game.CleanseBusy)
            {
                if (nearest != null && nearestDistance <= EngageRadius)
                {
                    Close(position, nearest, reach, self.Radius);
                    return;
                }
                Head(position, LingerPoint(), self.Radius, 1.5f);
                return;
            }
            var region = _game.ObjectiveRegion;
            if (region < 0)
            {
                if (nearest != null && nearestDistance <= WaitEngageRadius)
                {
                    Close(position, nearest, reach, self.Radius);
                    return;
                }
                Rest(position, self.Radius, now);
                return;
            }
            if (!_game.IsAwake(region))
            {
                if (nearest != null && nearestDistance <= WaitEngageRadius)
                {
                    Close(position, nearest, reach, self.Radius);
                    return;
                }
                Head(position, _game.WaitPoint(region, position), self.Radius, 0.6f);
                return;
            }
            if (FreeSurvivor(position, nearest, nearestDistance, reach, self.Radius))
            {
                return;
            }
            var mouth = _game.MouthCenter(region);
            var toMouth = mouth - position;
            var mouthDistance = toMouth.magnitude;
            if (_game.MouthHeld)
            {
                if (nearest != null && nearestDistance <= WaitEngageRadius)
                {
                    Close(position, nearest, reach, self.Radius);
                    return;
                }
                Head(position, mouth + Vector2.right * (_game.MouthHitRadius(region) + HoldGap), self.Radius, 1f);
                return;
            }
            var strike = reach + _game.MouthHitRadius(region) - StrikeSlack;
            var onSide = position.x >= mouth.x + strike * 0.35f;
            if (mouthDistance > strike)
            {
                _offSideSince = -1f;
            }
            else if (!onSide && _offSideSince < 0f)
            {
                _offSideSince = now;
            }
            var late = _offSideSince >= 0f && now - _offSideSince > OffSideGrace;
            if (mouthDistance <= strike && (onSide || late))
            {
                _attack = true;
                _move = toMouth / Mathf.Max(0.01f, mouthDistance) * 0.3f;
                return;
            }
            if (nearest != null && nearestDistance <= EngageRadius)
            {
                Close(position, nearest, reach, self.Radius);
                return;
            }
            Head(position, mouth + Vector2.right * (strike * 0.85f), self.Radius, 0.6f);
        }

        private bool FreeSurvivor(Vector2 position, Unit nearest, float nearestDistance, float reach, float radius)
        {
            var survivor = _game.Survivor;
            if (survivor == null || !survivor.Held || !_game.IsAwake(survivor.Region))
            {
                return false;
            }
            var cocoon = survivor.CocoonCenter;
            var offset = cocoon - position;
            var distance = offset.magnitude;
            if (distance > SurvivorDetour)
            {
                return false;
            }
            var strike = reach + survivor.HitRadius - StrikeSlack;
            if (distance <= strike)
            {
                _attack = true;
                _move = offset / Mathf.Max(0.01f, distance) * 0.3f;
                return true;
            }
            if (nearest != null && nearestDistance <= EngageRadius)
            {
                Close(position, nearest, reach, radius);
                return true;
            }
            Head(position, cocoon + Vector2.right * (strike * 0.8f), radius, 0.4f);
            return true;
        }

        private bool WatchRelease(Vector2 position, float radius)
        {
            var survivor = _game.Survivor;
            if (survivor == null || !survivor.Releasing || !survivor.Lingered)
            {
                return false;
            }
            var forward = CardView.Forward;
            var spot = StageRing.Spot(survivor.ManPosition, new Vector2(-forward.x, -forward.z), position, WatchRadius, WatchDegrees);
            Head(position, spot, radius, 0.5f);
            return true;
        }

        private void Close(Vector2 position, Unit target, float reach, float radius)
        {
            var away = position - target.Position;
            var edge = target.Position + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down) * (reach * 0.75f);
            Head(position, edge, radius, 0.2f);
        }

        private void Head(Vector2 position, Vector2 point, float radius, float stop)
        {
            var via = _roster.Detour(position, point);
            if (via != point)
            {
                point = via;
                stop = 0f;
            }
            var offset = point - position;
            var distance = offset.magnitude;
            if (distance <= stop)
            {
                _move = Vector2.zero;
                return;
            }
            var direction = _roster.Steer(position, offset / distance, radius);
            if (_now < _wanderUntil)
            {
                direction = new Vector2(Mathf.Cos(_wanderAngle), Mathf.Sin(_wanderAngle));
            }
            _move = direction * Mathf.Clamp01(distance / 1.5f + 0.3f);
        }

        private Vector2 MusterPoint(Vector2 position)
        {
            var cleansed = _game.CleansedRegions;
            if (cleansed <= 0 || cleansed >= WorldLayout.RegionCount)
            {
                return position;
            }
            return new Vector2(position.x, WorldLayout.WallZ(cleansed - 1) - SeamGap);
        }

        private Vector2 LingerPoint()
        {
            var beacon = _game.Beacon;
            var region = WorldLayout.RegionAt(new Vector3(beacon.x, 0f, beacon.y));
            if (region >= WorldLayout.WallCount)
            {
                return beacon + Vector2.down * LingerGap;
            }
            return new Vector2(beacon.x, Mathf.Min(beacon.y + LingerGap, WorldLayout.WallZ(region) - WallGap));
        }

        private void Rest(Vector2 position, float radius, float now)
        {
            var angle = now * 0.25f;
            var point = _game.Beacon + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * RestRadius;
            Head(position, point, radius, 1f);
        }

        private void TrackStuck(Vector2 position, float now)
        {
            if (_move.sqrMagnitude > 0.25f && (position - _lastPosition).sqrMagnitude < 0.0004f)
            {
                _stuckTimer += ThinkEvery;
                if (_stuckTimer >= StuckSeconds)
                {
                    _stuckTimer = 0f;
                    _wanderUntil = now + 0.8f;
                    _wanderAngle = Mathf.Atan2(_move.y, _move.x) + Mathf.PI * 0.5f;
                }
            }
            else
            {
                _stuckTimer = 0f;
            }
            _lastPosition = position;
        }

        private Vector2 Centroid(Vector2 position, float radius)
        {
            var horde = _roster.Horde;
            var sum = Vector2.zero;
            var count = 0;
            var radiusSqr = radius * radius;
            for (var i = 0; i < horde.Count; i++)
            {
                var unit = horde[i];
                if (!unit.Alive || unit.Asleep || (unit.Position - position).sqrMagnitude > radiusSqr)
                {
                    continue;
                }
                sum += unit.Position;
                count++;
            }
            return count > 0 ? sum / count : position;
        }
    }
}
