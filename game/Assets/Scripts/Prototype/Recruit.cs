using UnityEngine;

namespace Prototype
{
    public class Recruit : MonoBehaviour
    {
        private const float AggroRange = 6f;
        private const float LeashRange = 7f;
        private const float GoldenAngle = 2.39996f;

        private GameController _game;
        private RecruitKind _kind;
        private int _slot;
        private float _health;
        private float _maxHealth;
        private float _speed;
        private float _damage;
        private float _range;
        private float _cooldown;
        private float _attackTimer;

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
            switch (kind)
            {
                case RecruitKind.Melee:
                    _maxHealth = 14f;
                    _speed = 6.5f;
                    _damage = 2.5f;
                    _range = 0.9f;
                    _cooldown = 0.45f;
                    break;
                case RecruitKind.Ranged:
                    _maxHealth = 6f;
                    _speed = 5.5f;
                    _damage = 3f;
                    _range = 5.5f;
                    _cooldown = 0.9f;
                    break;
                default:
                    _maxHealth = 12f;
                    _speed = 5.2f;
                    _damage = 0.8f;
                    _range = 2.6f;
                    _cooldown = 0.6f;
                    break;
            }
            _health = _maxHealth;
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
            if (IsDead)
            {
                return;
            }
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
            if (_kind == RecruitKind.Melee)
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
            var target = _game.FindNearestHostile(position, _range);
            if (target == null)
            {
                return false;
            }
            if (_kind == RecruitKind.Ranged)
            {
                _game.FireBolt(position, target, _damage);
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
