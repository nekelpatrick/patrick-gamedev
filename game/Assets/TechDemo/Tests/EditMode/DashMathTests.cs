using NUnit.Framework;

namespace TechDemo.Tests
{
    public class DashMathTests
    {
        [Test]
        public void Step_HitchFrame_NeverPassesTheDistanceLeft()
        {
            Assert.AreEqual(1.5f, DashMath.Step(1.5f, 37.5f, 0.33f), 1e-5f);
        }

        [Test]
        public void Step_SteadyFrame_MovesAtDashSpeed()
        {
            Assert.AreEqual(0.625f, DashMath.Step(6f, 37.5f, 1f / 60f), 1e-5f);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 30f)]
        [TestCase(0.05f)]
        [TestCase(0.33f)]
        public void Step_AnyFrameRate_SumsToTheDashDistance(float deltaTime)
        {
            var left = 6f;
            var moved = 0f;
            for (var i = 0; i < 1000 && left > 0.0001f; i++)
            {
                var step = DashMath.Step(left, 37.5f, deltaTime);
                left -= step;
                moved += step;
            }
            Assert.AreEqual(6f, moved, 1e-4f, "the dash covers another distance at this frame rate");
        }

        [TestCase(0f, 37.5f, 0.016f)]
        [TestCase(-1f, 37.5f, 0.016f)]
        [TestCase(6f, 0f, 0.016f)]
        [TestCase(6f, 37.5f, 0f)]
        [TestCase(float.NaN, 37.5f, 0.016f)]
        public void Step_NothingLeftOrNoTime_MovesNothing(float left, float speed, float deltaTime)
        {
            Assert.AreEqual(0f, DashMath.Step(left, speed, deltaTime));
        }
    }
}
