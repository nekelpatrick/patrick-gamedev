using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    [Serializable]
    public struct AttackStep
    {
        [SerializeField, Min(0f), Tooltip("Seconds the step lasts. A queued press starts the next step when it ends.")] private float _duration;
        [SerializeField, Min(0f), Tooltip("Seconds into the step when the hit frame comes.")] private float _hitAt;

        public AttackStep(float duration, float hitAt)
        {
            _duration = duration;
            _hitAt = hitAt;
        }

        public float Duration => _duration;
        public float HitAt => _hitAt;
    }
}
