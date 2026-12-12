using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class AttackStepTests
    {
        [Test]
        public void Constructor_TenDistinctNumbers_EachLandsInItsOwnProperty()
        {
            var step = new AttackStep(90f, 160f, 3f, 5f, 10f, 0.4f, 0.14f, 1.1f, 0.09f, 0.3f);
            Assert.AreEqual(90f, step.Damage);
            Assert.AreEqual(160f, step.Arc);
            Assert.AreEqual(3f, step.Reach);
            Assert.AreEqual(5f, step.Knock);
            Assert.AreEqual(10f, step.Lift);
            Assert.AreEqual(0.4f, step.Duration);
            Assert.AreEqual(0.14f, step.HitAt);
            Assert.AreEqual(1.1f, step.Lunge);
            Assert.AreEqual(0.09f, step.Freeze);
            Assert.AreEqual(0.3f, step.Trauma);
        }
    }
}
