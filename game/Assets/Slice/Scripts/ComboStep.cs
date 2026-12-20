using System;
using UnityEngine;

namespace Slice
{
    [Serializable]
    public sealed class ComboStep
    {
        [SerializeField] private float _damage;
        [SerializeField] private float _range;
        [SerializeField] private float _arc;
        [SerializeField] private float _attackTime;
        [SerializeField] private float _hitAt;
        [SerializeField] private float _cooldown;
        [SerializeField] private float _knockback;
        [SerializeField] private float _stagger;
        [SerializeField] private float _lunge;
        [SerializeField] private float _hitStop;
        [SerializeField] private float _shake;

        public ComboStep(float damage, float range, float arc, float attackTime, float hitAt, float cooldown, float knockback, float stagger, float lunge, float hitStop, float shake)
        {
            _damage = damage;
            _range = range;
            _arc = arc;
            _attackTime = attackTime;
            _hitAt = hitAt;
            _cooldown = cooldown;
            _knockback = knockback;
            _stagger = stagger;
            _lunge = lunge;
            _hitStop = hitStop;
            _shake = shake;
        }

        public float Damage => _damage;
        public float Range => _range;
        public float Arc => _arc;
        public float AttackTime => _attackTime;
        public float HitAt => _hitAt;
        public float Cooldown => _cooldown;
        public float Knockback => _knockback;
        public float Stagger => _stagger;
        public float Lunge => _lunge;
        public float HitStop => _hitStop;
        public float Shake => _shake;
    }
}
