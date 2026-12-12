using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    [Serializable]
    public struct AttackStep
    {
        [SerializeField] private float _damage;
        [SerializeField, Tooltip("Full width of the strike in degrees.")] private float _arc;
        [SerializeField, Tooltip("Radius of the strike in world units.")] private float _reach;
        [SerializeField, Tooltip("Knockback given to each target hit.")] private float _knock;
        [SerializeField, Tooltip("Upward launch given to each target hit.")] private float _lift;
        [SerializeField, Min(0f), Tooltip("Seconds the step lasts. A queued press starts the next step when it ends.")] private float _duration;
        [SerializeField, Min(0f), Tooltip("Seconds into the step when the hit frame comes.")] private float _hitAt;
        [SerializeField, Tooltip("Distance the attacker moves forward during the step.")] private float _lunge;
        [SerializeField, Min(0f), Tooltip("Hitstop seconds when the step connects.")] private float _freeze;
        [SerializeField, Tooltip("Camera shake trauma added when the step connects, 0 to 1.")] private float _trauma;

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
