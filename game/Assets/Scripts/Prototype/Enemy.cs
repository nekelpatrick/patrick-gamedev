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

        private SpriteRenderer _renderer;
        private Vector2 _position;
        private float _speed;
        private float _damage;
        private float _reach;
        private float _hitTimer;
        private float _spacing;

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
            transform.position = position;
            transform.localScale = new Vector3(scale, scale, 1f);
            _renderer.color = color;
            _speed = speed;
            _damage = damage;
            _reach = radius + ReachBeyondBody;
            _hitTimer = 0f;
            _spacing = scale;
            HashIndex = -1;
        }

        public void Step(float deltaTime, Vector2 leader, Vector2 correction, bool corrupted)
        {
            var speed = corrupted ? _speed * _game.CorruptedSpeedMultiplier : _speed;
            var toLeader = leader - _position;
            var distanceSqr = toLeader.sqrMagnitude;
            if (distanceSqr > _reach * _reach)
            {
                _position += toLeader * (speed * deltaTime / Mathf.Sqrt(distanceSqr));
            }
            _position += Vector2.ClampMagnitude(correction * Stiffness, MaxCorrection);
            transform.position = _position;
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

        protected override void OnKilled()
        {
            _game.OnEnemyKilled(this);
        }
    }
}
