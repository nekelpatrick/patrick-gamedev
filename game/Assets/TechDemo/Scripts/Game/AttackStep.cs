using System;
using UnityEngine;

namespace TechDemo
{
    [Serializable]
    internal sealed class AttackStep
    {
        [SerializeField] private float _damage;
        [SerializeField] private float _arc;
        [SerializeField] private float _reach;
        [SerializeField] private float _knock;
        [SerializeField] private float _lift;
        [SerializeField] private float _duration;
        [SerializeField] private float _hitAt;
        [SerializeField] private float _lunge;
        [SerializeField] private float _freeze;
        [SerializeField] private float _trauma;

        public AttackStep(float damage, float arc, float reach, float knock, float lift, float duration, float hitAt, float lunge, float freeze, float trauma)
        {
            _damage = damage;
            _arc = arc;
            _reach = reach;
            _knock = knock;
            _lift = lift;
            _duration = duration;
            _hitAt = hitAt;
            _lunge = lunge;
            _freeze = freeze;
            _trauma = trauma;
        }

        public float Damage => _damage;
        public float Arc => _arc;
        public float Reach => _reach;
        public float Knock => _knock;
        public float Lift => _lift;
        public float Duration => _duration;
        public float HitAt => _hitAt;
        public float Lunge => _lunge;
        public float Freeze => _freeze;
        public float Trauma => _trauma;
    }
}
