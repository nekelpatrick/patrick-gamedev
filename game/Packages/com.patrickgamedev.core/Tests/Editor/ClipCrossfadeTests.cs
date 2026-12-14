using System;
using NUnit.Framework;
using PatrickGamedev.Core.Animation;

namespace PatrickGamedev.Core.Tests
{
    public class ClipCrossfadeTests
    {
        [Test]
        public void Crossfade_FirstFade_SnapsToTheTarget()
        {
            var fade = new ClipCrossfade(3);
            Assert.IsTrue(fade.FadeTo(1, 0.3f));
            Assert.AreEqual(1, fade.Target);
            Assert.IsFalse(fade.Fading);
            Assert.AreEqual(1f, fade.Weight(1));
            Assert.AreEqual(0f, fade.Weight(0));
        }

        [Test]
        public void Crossfade_Halfway_WeightsSumToOne()
        {
            var fade = new ClipCrossfade(3);
            fade.Snap(0);
            fade.FadeTo(2, 0.4f);
            fade.Step(0.2f);
            Assert.IsTrue(fade.Fading);
            Assert.AreEqual(0.5f, fade.Weight(2), 1e-4f);
            Assert.AreEqual(1f, fade.Weight(0) + fade.Weight(1) + fade.Weight(2), 1e-5f);
        }

        [Test]
        public void Crossfade_FadeEnds_TargetHoldsFullWeight()
        {
            var fade = new ClipCrossfade(2);
            fade.Snap(0);
            fade.FadeTo(1, 0.25f);
            fade.Step(0.1f);
            fade.Step(0.2f);
            Assert.IsFalse(fade.Fading);
            Assert.AreEqual(1f, fade.Weight(1));
            Assert.AreEqual(0f, fade.Weight(0));
            Assert.IsFalse(fade.Step(0.1f), "a settled crossfade still reports a change");
        }

        [Test]
        public void Crossfade_SameTarget_KeepsTheRunningFade()
        {
            var fade = new ClipCrossfade(2);
            fade.Snap(0);
            fade.FadeTo(1, 1f);
            fade.Step(0.5f);
            float halfway = fade.Weight(1);
            Assert.IsFalse(fade.FadeTo(1, 1f), "asking for the clip already fading in restarted the fade");
            Assert.AreEqual(halfway, fade.Weight(1));
        }

        [Test]
        public void Crossfade_InterruptedFade_StartsFromTheBlendItReached()
        {
            var fade = new ClipCrossfade(3);
            fade.Snap(0);
            fade.FadeTo(1, 1f);
            fade.Step(0.5f);
            float first = fade.Weight(0);
            float second = fade.Weight(1);
            fade.FadeTo(2, 1f);
            Assert.AreEqual(first, fade.Weight(0), 1e-6f, "the new fade jumped the old clip's weight");
            Assert.AreEqual(second, fade.Weight(1), 1e-6f, "the new fade jumped the fading clip's weight");
            fade.Step(0.3f);
            Assert.AreEqual(1f, fade.Weight(0) + fade.Weight(1) + fade.Weight(2), 1e-5f);
            Assert.Less(fade.Weight(0), first);
            Assert.Less(fade.Weight(1), second);
        }

        [Test]
        public void Crossfade_NoSeconds_Snaps()
        {
            var fade = new ClipCrossfade(2);
            fade.Snap(0);
            fade.FadeTo(1, 0f);
            Assert.IsFalse(fade.Fading);
            Assert.AreEqual(1f, fade.Weight(1));
        }

        [Test]
        public void Crossfade_SlotOutsideRange_Throws()
        {
            var fade = new ClipCrossfade(2);
            Assert.Throws<ArgumentOutOfRangeException>(() => fade.FadeTo(2, 0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => fade.Snap(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClipCrossfade(0));
        }

        [Test]
        public void Crossfade_Smooth_EasesInAndOut()
        {
            Assert.AreEqual(0f, ClipCrossfade.Smooth(-1f));
            Assert.AreEqual(0.5f, ClipCrossfade.Smooth(0.5f), 1e-6f);
            Assert.AreEqual(1f, ClipCrossfade.Smooth(2f));
            Assert.Less(ClipCrossfade.Smooth(0.1f), 0.1f);
        }
    }
}
