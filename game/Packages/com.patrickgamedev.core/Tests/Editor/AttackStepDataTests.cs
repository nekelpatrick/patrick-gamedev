using System;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PatrickGamedev.Core.Tests
{
    public class AttackStepDataTests
    {
        [Test]
        public void NewAsset_Defaults_BufferOpensAtPoint3AndGraceLastsPoint32Seconds()
        {
            var data = ScriptableObject.CreateInstance<AttackStepData>();
            try
            {
                Assert.AreEqual(0.3f, data.BufferOpens);
                Assert.AreEqual(0.32f, data.GraceSeconds);
                Assert.AreEqual(0, data.Count);
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void Create_SourceArrayEditedAfterwards_KeepsTheOriginalSteps()
        {
            var steps = new[] { new AttackStep(0.5f, 0.1f) };
            var data = AttackStepData.Create(0.5f, 0.2f, steps);
            try
            {
                steps[0] = new AttackStep(2f, 1f);
                Assert.AreEqual(1, data.Count);
                Assert.AreEqual(0.1f, data[0].HitAt);
                Assert.AreEqual(0.5f, data[0].Duration);
                Assert.AreEqual(0.5f, data.BufferOpens);
                Assert.AreEqual(0.2f, data.GraceSeconds);
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void Create_NoSteps_Throws()
        {
            Assert.Throws<ArgumentException>(() => AttackStepData.Create(0.3f, 0.32f));
            Assert.Throws<ArgumentException>(() => AttackStepData.Create(0.3f, 0.32f, null));
        }
    }
}
