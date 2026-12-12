using UnityEngine;

namespace Prototype
{
    public class Recruit : MonoBehaviour
    {
        private const float AggroRange = 6f;
        private const float LeashRange = 7f;
        private const float GoldenAngle = 2.39996f;
        private const float HitCooldown = 0.5f;

        private GameController _game;
        private RecruitKind _kind;
        private int _slot;
        private float _health;
        private float _maxHealth;
        private float _speed;
        private float _damage;
        private float _range;
        private float _cooldown;
        private float _area;
        private float _attackTimer;
        private float _hitReadyAt;

        public RecruitKind Kind => _kind;
        public float MaxHealth => _maxHealth;
        public float Range => _range;
        public bool IsDead => _health <= 0f;
        public bool IsHurt => !IsDead && _health < _maxHealth;

        public void Heal(float amount)
        {
            if (!IsHurt)
            {
                return;
            }
            _health = Mathf.Min(_maxHealth, _health + amount);
        }

        public void Init(GameController game, RecruitKind kind, int slot)
        {
            _game = game;
            _kind = kind;
            _slot = slot;
            var stats = RecruitStats.For(kind);
            _maxHealth = stats.MaxHealth;
            _speed = stats.Speed;
            _damage = stats.Damage;
            _range = stats.Range;
            _cooldown = stats.Cooldown;
            _area = stats.Area;
            _health = _maxHealth;
            _hitReadyAt = 0f;
        }

        public void Wound(float fraction)
        {
            _health = Mathf.Max(1f, _maxHealth * Mathf.Clamp01(fraction));
        }

        public void SetSlot(int slot)
        {
            _slot = slot;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || Time.time < _hitReadyAt)
            {
                return;
            }
            _hitReadyAt = Time.time + HitCooldown;
            _health -= amount;
            if (_health <= 0f)
            {
                _game.OnRecruitKilled(this);
            }
        }

        private void Update()
        {
            if (IsDead || _game.IsPaused)
            {
                return;
            }
            var leader = _game.Leader;
            if (leader == null)
            {
                return;
            }
            Vector2 leaderPosition = leader.transform.position;
            Vector2 position = transform.position;
            var destination = leaderPosition + SlotOffset(_slot);
            if (_kind == RecruitKind.Melee || _kind == RecruitKind.Lantern)
            {
                var target = _game.FindNearestHostile(position, AggroRange);
                if (target != null)
                {
                    Vector2 targetPosition = target.transform.position;
                    if ((targetPosition - leaderPosition).sqrMagnitude < LeashRange * LeashRange)
                    {
                        destination = targetPosition;
                    }
                }
            }
            position = Vector2.MoveTowards(position, destination, _speed * Time.deltaTime);
            transform.position = position;
            _attackTimer -= Time.deltaTime;
            if (_attackTimer > 0f || !Attack(position))
            {
                return;
            }
            _attackTimer = _cooldown;
        }

        private bool Attack(Vector2 position)
        {
            if (_kind == RecruitKind.Aura)
            {
                return _game.HealAlliesInRadius(position, _range, _damage) > 0;
            }
            var target = _kind == RecruitKind.Ranged ? _game.FindNearestLitHostile(position, _range) : _game.FindNearestHostile(position, _range);
            if (target == null)
            {
                return false;
            }
            if (_kind == RecruitKind.Ranged)
            {
                _game.FireBolt(position, target, _damage);
            }
            else if (_kind == RecruitKind.Lantern)
            {
                _game.DamageHostilesInRadius(target.transform.position, _area, _damage, false);
            }
            else
            {
                target.TakeDamage(_damage);
            }
            return true;
        }

        private static Vector2 SlotOffset(int slot)
        {
            var angle = slot * GoldenAngle;
            var radius = 1.3f + 0.45f * Mathf.Sqrt(slot);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
    }
}
