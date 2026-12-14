namespace PatrickGamedev.Core.Tests
{
    public sealed class FakeRagdoll : IRagdoll
    {
        public bool Simulating { get; set; } = true;

        public int Freezes { get; private set; }

        public void Freeze()
        {
            Freezes++;
            Simulating = false;
        }
    }
}
