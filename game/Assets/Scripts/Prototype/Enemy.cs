using UnityEngine;

namespace Prototype
{
    public class Enemy : Hostile
    {
        private const float HitCooldown = 0.5f;
        private const float ReachBeyondBody = 0.35f;

        private float _speed;
        private float _damage;
        private float _reach;
        private float _hitTimer;

        public void Init(GameController game, float health, float speed, float damage, float radius)
        {
            InitHostile(game, health, radius);
            _speed = speed;
            _damage = damage;
            _reach = radius + ReachBeyondBody;
        }

        protected override void OnKilled()
        {
            _game.OnEnemyKilled();
        }

        private void Update()
        {
            if (IsDead || _game.IsPaused)
            {
                return;
            }
            var leader = _game.Leader;
            if (leader == null || leader.IsDead)
            {
                return;
            }
            Vector2 position = transform.position;
            var toLeader = (Vector2)leader.transform.position - position;
            if (toLeader.sqrMagnitude > 0.01f)
            {
                var speed = _game.IsCorrupted(position) ? _speed * _game.CorruptedSpeedMultiplier : _speed;
                position += toLeader.normalized * (speed * Time.deltaTime);
                transform.position = position;
            }
            _hitTimer -= Time.deltaTime;
            if (_hitTimer > 0f)
            {
                return;
            }
            if (_game.TryHitUnitAt(position, _reach, _damage))
            {
                _hitTimer = HitCooldown;
            }
        }
    }
}
