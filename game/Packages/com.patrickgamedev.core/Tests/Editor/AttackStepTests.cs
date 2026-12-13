using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace PatrickGamedev.Core.Tests
{
    public class AttackStepTests
    {
        [Test]
        public void Constructor_DurationAndHitAt_EachLandsInItsOwnProperty()
        {
            var step = new AttackStep(0.4f, 0.14f);
            Assert.AreEqual(0.4f, step.Duration);
            Assert.AreEqual(0.14f, step.HitAt);
        }

        [Test]
        public void Fields_CoreAttackStep_HoldOnlyDurationAndHitAt()
        {
            var names = new List<string>();
            foreach (var field in typeof(AttackStep).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                names.Add(field.Name);
            }
            names.Sort(StringComparer.Ordinal);
            CollectionAssert.AreEqual(new[] { "_duration", "_hitAt" }, names);
        }
    }
}
