using System.Collections.Generic;

namespace PatrickGamedev.Core.Tests
{
    public sealed class AttackChainLog : IAttackChainHandler
    {
        private readonly List<string> _events = new List<string>();

        public AttackChain CancelOnHit { get; set; }
        public int StepTicks { get; private set; }
        public int LastTickStep { get; private set; } = -1;
        public float LastStepTime { get; private set; }
        public float LastDeltaTime { get; private set; }
        public float StepDeltaSum { get; private set; }
        public float PreviousStepDeltaSum { get; private set; }

        public string Events => string.Join(", ", _events);

        public void OnStepStarted(int step)
        {
            _events.Add("start " + step);
            PreviousStepDeltaSum = StepDeltaSum;
            StepDeltaSum = 0f;
        }

        public void OnStepTick(int step, float stepTime, float deltaTime)
        {
            StepTicks++;
            LastTickStep = step;
            LastStepTime = stepTime;
            LastDeltaTime = deltaTime;
            StepDeltaSum += deltaTime;
        }

        public void OnHitFrame(int step)
        {
            _events.Add("hit " + step);
            if (CancelOnHit != null)
            {
                CancelOnHit.Cancel();
            }
        }

        public void OnChainEnded(int step)
        {
            _events.Add("end " + step);
        }
    }
}
