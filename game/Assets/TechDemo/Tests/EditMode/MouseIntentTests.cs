using NUnit.Framework;

namespace TechDemo.Tests
{
    public class MouseIntentTests
    {
        [Test]
        public void Active_Fresh_IsOff()
        {
            Assert.IsFalse(new MouseIntent().Active(0f));
        }

        [Test]
        public void Move_SmallTwitch_DoesNotTakeTheFacing()
        {
            var intent = new MouseIntent();
            intent.Move(3f, 1f);
            intent.Move(3f, 1.02f);
            Assert.IsFalse(intent.Active(1.03f));
        }

        [Test]
        public void Move_FortyPixelsOverAFewFrames_TakesTheFacing()
        {
            var intent = new MouseIntent();
            for (var i = 0; i < 5; i++)
            {
                intent.Move(8f, 1f + i * 0.016f);
            }
            Assert.IsTrue(intent.Active(1.1f));
        }

        [Test]
        public void Move_TravelSpreadAcrossLongPauses_IsForgotten()
        {
            var intent = new MouseIntent();
            for (var i = 0; i < 6; i++)
            {
                intent.Move(9f, i * 0.5f);
            }
            Assert.IsFalse(intent.Active(2.6f));
        }

        [Test]
        public void Click_AnyClick_TakesTheFacingForTheHold()
        {
            var intent = new MouseIntent();
            intent.Click(5f);
            Assert.IsTrue(intent.Active(5f + MouseIntent.HoldSeconds - 0.01f));
            Assert.IsFalse(intent.Active(5f + MouseIntent.HoldSeconds + 0.01f));
        }

        [Test]
        public void Drop_PadTakesOver_ReleasesTheFacing()
        {
            var intent = new MouseIntent();
            intent.Click(1f);
            intent.Drop();
            Assert.IsFalse(intent.Active(1.1f));
        }
    }
}
