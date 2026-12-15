using NUnit.Framework;

namespace TechDemo.Tests
{
    public class MoteSplitTests
    {
        [Test]
        public void Motes_SmallReward_OneMotePerPoint()
        {
            Assert.AreEqual(3, MoteSplit.Motes(3));
        }

        [Test]
        public void Motes_LargeReward_CapsTheStream()
        {
            Assert.AreEqual(MoteSplit.MaxMotes, MoteSplit.Motes(40));
        }

        [Test]
        public void Share_LargeReward_EveryPointArrives()
        {
            var count = 26;
            var motes = MoteSplit.Motes(count);
            var sum = 0;
            for (var i = 0; i < motes; i++)
            {
                sum += MoteSplit.Share(count, motes, i);
            }
            Assert.AreEqual(count, sum);
        }

        [Test]
        public void Share_UnevenReward_MotesDifferByAtMostOne()
        {
            var first = MoteSplit.Share(26, 8, 0);
            var last = MoteSplit.Share(26, 8, 7);
            Assert.LessOrEqual(first - last, 1);
            Assert.GreaterOrEqual(last, 1);
        }
    }
}
