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
        private const int ThinWaves = 14;
        private const float StuckSeconds = 1.6f;

        private readonly Roster _roster;
        private readonly DemoGame _game;
        private Vector2 _move;
        private Vector2 _lastPosition;
        private float _thinkTimer;
        private float _now;
        private float _stuckTimer;
        private float _wanderUntil;
        private float _wanderAngle;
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
            input.Move = _move;
            input.Attack = _attack;
            input.Dash = _dash;
            input.Howl = _howl;
            _dash = false;
            _howl = false;
        }

        private void Think(CommanderControl commander, float now)
        {
            _now = now;
            var self = commander.Unit;
            var position = self.Position;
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
                var toEnemy = nearest.Position - position;
                _move = toEnemy.normalized * 0.35f;
                return;
            }
            if (_retreat)
            {
                Head(position, _game.RallyPoint, self.Radius, 1.5f);
                return;
            }
            if (_game.AliveEnemies <= ThinWaves &&_game.NearestOpenMouth(position, 200f, out var mouth))
            {
                var toMouth = mouth - position;
                if (toMouth.magnitude <= reach + _game.MouthReach)
                {
                    _attack = true;
                    _move = toMouth.normalized * 0.3f;
                    return;
                }
                Head(position, mouth, self.Radius, 0.5f);
                return;
            }
            if (nearest != null)
            {
                var edge = nearest.Position + (position - nearest.Position).normalized * (reach * 0.75f);
                Head(position, edge, self.Radius, 0.2f);
                return;
            }
            Wander(position, self.Radius, now);
        }

        private void Head(Vector2 position, Vector2 point, float radius, float stop)
        {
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

        private void Wander(Vector2 position, float radius, float now)
        {
            var angle = now * 0.25f;
            var point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 8f;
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
                if (!unit.Alive || (unit.Position - position).sqrMagnitude > radiusSqr)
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
