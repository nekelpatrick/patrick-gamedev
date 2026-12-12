namespace PatrickGamedev.Core
{
    public interface IAttackChainHandler
    {
        void OnStepStarted(int step);
        void OnStepTick(int step, float stepTime, float deltaTime);
        void OnHitFrame(int step);
        void OnChainEnded(int step);
    }
}
