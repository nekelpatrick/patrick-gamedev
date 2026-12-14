namespace PatrickGamedev.Core
{
    public interface IRagdoll
    {
        bool Simulating { get; }

        void Freeze();
    }
}
