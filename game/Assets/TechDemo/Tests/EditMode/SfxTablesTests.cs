using System;
using NUnit.Framework;

namespace TechDemo.Tests
{
    public class SfxTablesTests
    {
        [Test]
        public void KindTables_EverySfxKind_HasAnEntryInEachTable()
        {
            var kinds = Enum.GetValues(typeof(SfxKind)).Length;
            Assert.AreEqual(kinds, DemoAudio.KindCount);
            Assert.AreEqual(kinds, DemoAudio.KindVoices.Length, "voice limits");
            Assert.AreEqual(kinds, DemoAudio.KindJitter.Length, "pitch jitter");
            Assert.AreEqual(kinds, DemoAudio.KindGlobal.Length, "global flags");
        }

        [Test]
        public void KindVoices_EveryKind_AllowsAtLeastOneVoice()
        {
            for (var i = 0; i < DemoAudio.KindVoices.Length; i++)
            {
                Assert.GreaterOrEqual(DemoAudio.KindVoices[i], 1, ((SfxKind)i).ToString());
            }
        }
    }
}
