using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class TraumaShakeTests
    {
        [Test]
        public void Add_PastOne_ClampsToOne()
        {
            var shake = new TraumaShake(1f);
            shake.Add(0.7f);
            shake.Add(0.7f);
            Assert.AreEqual(1f, shake.Trauma);
        }

        [Test]
        public void Tick_LongerThanDecay_ReachesZeroAndStopsShaking()
        {
            var shake = new TraumaShake(2f, decayPerSecond: 2f);
            shake.Add(1f);
            shake.Tick(1f);
            Assert.AreEqual(0f, shake.Trauma);
            Assert.AreEqual(Vector2.zero, shake.Offset(3.3f));
            Assert.AreEqual(0f, shake.Angle(3.3f));
        }

        [Test]
        public void Offset_FullTrauma_StaysWithinMaxOffset()
        {
            var shake = new TraumaShake(3f, maxOffset: 0.5f);
            shake.Add(1f);
            for (var i = 0; i < 200; i++)
            {
                var offset = shake.Offset(i * 0.013f);
                Assert.LessOrEqual(Mathf.Abs(offset.x), 0.5001f);
                Assert.LessOrEqual(Mathf.Abs(offset.y), 0.5001f);
            }
        }
    }
}
