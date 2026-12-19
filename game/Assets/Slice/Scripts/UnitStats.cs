using System;
using UnityEngine;

namespace Slice
{
    [Serializable]
    public sealed class UnitStats
    {
        [SerializeField] private float _maxHealth;
        [SerializeField] private float _moveSpeed;
        [SerializeField] private float _turnSpeed;
        [SerializeField] private float _damage;
        [SerializeField] private float _range;
        [SerializeField] private float _arc;
        [SerializeField] private float _attackTime;
        [SerializeField] private float _hitAt;
        [SerializeField] private float _cooldown;
        [SerializeField] private float _knockback;
        [SerializeField] private float _stun;

        public UnitStats(float maxHealth, float moveSpeed, float turnSpeed, float damage, float range, float arc, float attackTime, float hitAt, float cooldown, float knockback, float stun)
        {
            _maxHealth = maxHealth;
            _moveSpeed = moveSpeed;
            _turnSpeed = turnSpeed;
            _damage = damage;
            _range = range;
            _arc = arc;
            _attackTime = attackTime;
            _hitAt = hitAt;
            _cooldown = cooldown;
            _knockback = knockback;
            _stun = stun;
        }

        public float MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float TurnSpeed => _turnSpeed;
        public float Damage => _damage;
        public float Range => _range;
        public float Arc => _arc;
        public float AttackTime => _attackTime;
        public float HitAt => _hitAt;
        public float Cooldown => _cooldown;
        public float Knockback => _knockback;
        public float Stun => _stun;
    }
}