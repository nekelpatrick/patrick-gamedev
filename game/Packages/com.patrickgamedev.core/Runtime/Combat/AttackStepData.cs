using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    [CreateAssetMenu(fileName = nameof(AttackStepData), menuName = "Patrick Gamedev/Combat/Attack Step Data")]
    public sealed class AttackStepData : ScriptableObject
    {
        public const float DefaultBufferOpens = 0.3f;
        public const float DefaultGraceSeconds = 0.32f;

        [SerializeField] private AttackStep[] _steps = Array.Empty<AttackStep>();
        [SerializeField, Range(0f, 1f), Tooltip("Share of a step that must pass before a press is queued for the next step.")] private float _bufferOpens = DefaultBufferOpens;
        [SerializeField, Min(0f), Tooltip("Seconds after a step ends in which a press still continues the chain. The last step opens none.")] private float _graceSeconds = DefaultGraceSeconds;

        public int Count => _steps.Length;
        public float BufferOpens => _bufferOpens;
        public float GraceSeconds => _graceSeconds;

        public AttackStep this[int index] => _steps[index];

        public static AttackStepData Create(float bufferOpens, float graceSeconds, params AttackStep[] steps)
        {
            if (steps == null || steps.Length == 0)
            {
                throw new ArgumentException("Attack step data needs at least one step.", nameof(steps));
            }
            var data = CreateInstance<AttackStepData>();
            data._steps = (AttackStep[])steps.Clone();
            data._bufferOpens = bufferOpens;
            data._graceSeconds = graceSeconds;
            return data;
        }
    }
}
