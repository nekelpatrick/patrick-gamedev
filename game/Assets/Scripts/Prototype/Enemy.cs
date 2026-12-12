using UnityEngine;

namespace Prototype
{
    public class Enemy : Hostile
    {
        private const float HitCooldown = 0.5f;
        private const float ReachBeyondBody = 0.35f;
        private const float Stiffness = 0.8f;
        private const float MaxCorrection = 0.25f;
        private const float ArmyReach = 9f;
        private const float FlashSeconds = 0.07f;
        private const float HitKnockSpeed = 4f;
        private const float KnockDecay = 10f;

        private SpriteRenderer _renderer;
        private Color _color;
        private Vector2 _position;
        private Vector2 _knock;
        private Vector2 _lastLeader;
        private float _speed;
        private float _damage;
        private float _reach;
        private float _hitTimer;
        private float _spacing;
        private float _mass;
        private float _flash;

        public Vector2 Position => _position;
        public float Spacing => _spacing;
        public int HashIndex { get; set; } = -1;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        public void Spawn(GameController game, Vector2 position, Color color, float scale, float health, float speed, float damage)
        {
            var radius = scale * 0.5f;
            InitHostile(game, health, radius);
            _position = position;
            _lastLeader = position;
            _knock = Vector2.zero;
            transform.position = position;
            transform.localScale = new Vector3(scale, scale, 1f);
            _color = color;
            _renderer.color = color;
            _flash = 0f;
            _speed = speed;
            _damage = damage;
            _reach = radius + ReachBeyondBody;
            _hitTimer = 0f;
            _spacing = scale;
            _mass = scale * scale;
            HashIndex = -1;
        }

        public void Knock(Vector2 direction, float speed)
        {
            _knock += direction * (speed / _mass);
        }

        public void Step(float deltaTime, Vector2 leader, Vector2 correction, bool corrupted)
        {
            _lastLeader = leader;
            var speed = corrupted ? _speed * _game.CorruptedSpeedMultiplier : _speed;
            var toLeader = leader - _position;
            var distanceSqr = toLeader.sqrMagnitude;
            if (distanceSqr > _reach * _reach)
            {
                _position += toLeader * (speed * deltaTime / Mathf.Sqrt(distanceSqr));
            }
            if (_knock.sqrMagnitude > 0.0001f)
            {
                _position += _knock * deltaTime;
                _knock *= Mathf.Exp(-KnockDecay * deltaTime);
            }
            _position += Vector2.ClampMagnitude(correction * Stiffness, MaxCorrection);
            transform.position = _position;
            if (_flash > 0f)
            {
                _flash -= deltaTime;
                if (_flash <= 0f)
                {
                    _renderer.color = _color;
                }
            }
            _hitTimer -= deltaTime;
            if (_hitTimer > 0f || distanceSqr > ArmyReach * ArmyReach)
            {
                return;
            }
            if (_game.TryHitUnitAt(_position, _reach, _damage))
            {
                _hitTimer = HitCooldown;
            }
        }

        protected override void OnDamaged(float amount)
        {
            _flash = FlashSeconds;
            _renderer.color = Color.white;
            var away = _position - _lastLeader;
            var distance = away.magnitude;
            if (distance > 0.0001f)
            {
                Knock(away / distance, HitKnockSpeed);
            }
        }

        protected override void OnKilled()
        {
            _game.OnEnemyKilled(this);
        }
    }
}
