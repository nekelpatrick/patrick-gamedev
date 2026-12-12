using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void NextUInt_SameSeed_SameSequence()
        {
            var a = new SeededRandom(1234);
            var b = new SeededRandom(1234);
            for (var i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.NextUInt(), b.NextUInt());
            }
        }

        [Test]
        public void Value_ManyDraws_StaysInUnitIntervalAndCoversBothHalves()
        {
            var random = new SeededRandom(5);
            var low = 0;
            for (var i = 0; i < 10000; i++)
            {
                var value = random.Value();
                Assert.GreaterOrEqual(value, 0f);
                Assert.Less(value, 1f);
                if (value < 0.5f)
                {
                    low++;
                }
            }
            Assert.That(low, Is.InRange(4700, 5300));
        }

        [Test]
        public void RangeInt_ManyDraws_StaysInBounds()
        {
            var random = new SeededRandom(9);
            for (var i = 0; i < 1000; i++)
            {
                Assert.That(random.Range(3, 7), Is.InRange(3, 6));
            }
            Assert.AreEqual(4, random.Range(4, 4));
        }
    }
}
