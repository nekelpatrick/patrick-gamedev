using NUnit.Framework;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class PitchLadderTests
    {
        private static readonly float Semitone = Mathf.Pow(2f, 1f / 12f);

        [Test]
        public void Next_FirstCall_ReturnsUnison()
        {
            Assert.AreEqual(1f, new PitchLadder().Next(3f), 0.0001f);
        }

        [Test]
        public void Next_CallsInsideWindow_ClimbOneSemitoneEach()
        {
            var ladder = new PitchLadder(0.5f, 12);
            ladder.Next(0f);
            Assert.AreEqual(Semitone, ladder.Next(0.1f), 0.0001f);
            Assert.AreEqual(Semitone * Semitone, ladder.Next(0.2f), 0.0001f);
        }

        [Test]
        public void Next_ManyQuickCalls_StopAtMaxSteps()
        {
            var ladder = new PitchLadder(0.5f, 3);
            var pitch = 0f;
            for (var i = 0; i < 10; i++)
            {
                pitch = ladder.Next(i * 0.01f);
            }
            Assert.AreEqual(Mathf.Pow(2f, 3f / 12f), pitch, 0.0001f);
            Assert.AreEqual(3, ladder.Step);
        }

        [Test]
        public void Next_GapLongerThanWindow_StartsOver()
        {
            var ladder = new PitchLadder(0.5f, 12);
            ladder.Next(0f);
            ladder.Next(0.1f);
            Assert.AreEqual(1f, ladder.Next(1f), 0.0001f);
        }

        [Test]
        public void Reset_AfterClimb_StartsOver()
        {
            var ladder = new PitchLadder(0.5f, 12);
            ladder.Next(0f);
            ladder.Next(0.1f);
            ladder.Reset();
            Assert.AreEqual(1f, ladder.Next(0.2f), 0.0001f);
        }
    }
}
