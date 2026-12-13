using System;
using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class AttackChain
    {
        private readonly IAttackChainHandler _handler;
        private AttackStepData _data;
        private float _stepTime;
        private float _graceUntil = float.NegativeInfinity;
        private int _step;
        private int _nextStep;
        private int _version;
        private bool _attacking;
        private bool _hitFrameReached;
        private bool _queued;
        private bool _pressed;

        public AttackChain(AttackStepData data, IAttackChainHandler handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            _handler = handler;
            Reset(data);
        }

        public AttackStepData Data => _data;
        public bool IsAttacking => _attacking;
        public int Step => _step;
        public float StepTime => _stepTime;
        public bool HitFrameReached => _hitFrameReached;
        public bool IsQueued => _queued;

        public void Press()
        {
            _pressed = true;
        }

        public void Tick(float now, float deltaTime)
        {
            if (!(deltaTime > 0f))
            {
                return;
            }
            if (!_attacking)
            {
                if (_pressed)
                {
                    _pressed = false;
                    Begin(now <= _graceUntil ? _nextStep : 0);
                }
                return;
            }
            if (_pressed)
            {
                _pressed = false;
                if (_stepTime + deltaTime >= _data[_step].Duration * _data.BufferOpens)
                {
                    _queued = true;
                }
            }
            var rest = deltaTime;
            while (true)
            {
                var version = _version;
                var step = _data[_step];
                var slice = rest;
                if (_stepTime + rest >= step.Duration)
                {
                    slice = Mathf.Max(0f, step.Duration - _stepTime);
                    _stepTime = Mathf.Max(_stepTime, step.Duration);
                }
                else
                {
                    _stepTime += rest;
                }
                rest -= slice;
                if (slice > 0f)
                {
                    _handler.OnStepTick(_step, _stepTime, slice);
                    if (version != _version)
                    {
                        return;
                    }
                }
                if (!_hitFrameReached && _stepTime >= step.HitAt)
                {
                    _hitFrameReached = true;
                    _handler.OnHitFrame(_step);
                    if (version != _version)
                    {
                        return;
                    }
                }
                if (_stepTime < step.Duration)
                {
                    return;
                }
                var last = _step >= _data.Count - 1;
                var next = last ? 0 : _step + 1;
                if (!_queued)
                {
                    _attacking = false;
                    _nextStep = next;
                    _graceUntil = last ? float.NegativeInfinity : now - rest + _data.GraceSeconds;
                    _handler.OnChainEnded(_step);
                    return;
                }
                Begin(next);
                if (_version != version + 1 || rest <= 0f)
                {
                    return;
                }
            }
        }

        public void StartStep(int step)
        {
            _pressed = false;
            Begin(step);
        }

        public void Cancel()
        {
            _attacking = false;
            _queued = false;
            _pressed = false;
            _version++;
        }

        public void Reset()
        {
            _attacking = false;
            _hitFrameReached = false;
            _queued = false;
            _pressed = false;
            _step = 0;
            _nextStep = 0;
            _stepTime = 0f;
            _graceUntil = float.NegativeInfinity;
            _version++;
        }

        public void Reset(AttackStepData data)
        {
            if (data == null || data.Count == 0)
            {
                throw new ArgumentException("An attack chain needs step data with at least one step.", nameof(data));
            }
            _data = data;
            Reset();
        }

        private void Begin(int step)
        {
            _step = Mathf.Clamp(step, 0, _data.Count - 1);
            _attacking = true;
            _stepTime = 0f;
            _hitFrameReached = false;
            _queued = false;
            _version++;
            _handler.OnStepStarted(_step);
        }
    }
}
