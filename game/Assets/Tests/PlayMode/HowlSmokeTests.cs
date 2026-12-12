using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class HowlSmokeTests
    {
        private const float FrameCap = 0.05f;

        private NightController _night;
        private float _maxDeltaTime;

        [UnitySetUp]
        public IEnumerator BeginTheNight()
        {
            _maxDeltaTime = Time.maximumDeltaTime;
            Time.maximumDeltaTime = FrameCap;
            yield return null;
            _night = NightController.Begin();
            _night.SetSpitting(false);
            _night.ClearHorde();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ReturnToTheDay()
        {
            NightController.ReturnToDay();
            TimeControl.Arbiter.Reset();
            Time.timeScale = 1f;
            Time.maximumDeltaTime = _maxDeltaTime;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Howl_EnemiesInsideItsRadius_AllLeaveTheGroundAndOneOutsideStays()
        {
            var wolf = _night.Wolf;
            Vector2 at = wolf.transform.position;
            var radius = _night.HowlRadius;
            var near = _night.SpawnEnemyAt(at + Vector2.right * 1.2f, 1000f);
            var middle = _night.SpawnEnemyAt(at + Vector2.up * (radius * 0.6f), 1000f);
            var edge = _night.SpawnEnemyAt(at + new Vector2(-0.7f, -0.7f) * (radius * 0.9f), 1000f);
            var outside = _night.SpawnEnemyAt(at + Vector2.left * (radius + 1.5f), 1000f);
            Assert.IsTrue(wolf.Howl(), "the howl did not start");
            var deadline = Time.realtimeSinceStartup + 1f;
            while (!near.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(near.IsAirborne, "the nearest enemy stayed on the ground");
            Assert.IsTrue(middle.IsAirborne, "an enemy at mid range stayed on the ground");
            Assert.IsTrue(edge.IsAirborne, "an enemy near the edge stayed on the ground");
            Assert.IsFalse(outside.IsAirborne, "the howl lifted an enemy beyond its radius");
            Assert.AreEqual(3, _night.ComboCount, "each lifted enemy did not count one hit");
        }

        [UnityTest]
        public IEnumerator Howl_LeftAlone_TheEnemyComesDownAfterItsAirTime()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 2f, 1000f);
            Assert.IsTrue(wolf.Howl(), "the howl did not start");
            var deadline = Time.realtimeSinceStartup + 1f;
            while (!enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            var liftedAt = Time.time;
            deadline = Time.realtimeSinceStartup + 3f;
            while (enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(enemy.IsAirborne, "the enemy never came down");
            Assert.AreEqual(_night.HowlAirSeconds, Time.time - liftedAt, 0.1f, "the enemy stayed up for the wrong time");
        }

        [UnityTest]
        public IEnumerator Howl_UsedOnce_TheSecondWaitsForTheRefill()
        {
            var wolf = _night.Wolf;
            Assert.AreEqual(1, wolf.HowlCharges, "the night began without a howl");
            Assert.IsTrue(wolf.Howl(), "the first howl did not start");
            var deadline = Time.realtimeSinceStartup + 2f;
            while (wolf.State != Wolf.WolfState.Free && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(Wolf.WolfState.Free, wolf.State, "the wolf never finished howling");
            Assert.IsFalse(wolf.Howl(), "a second howl went before the refill");
            Assert.AreEqual(Wolf.WolfState.Free, wolf.State, "a refused howl changed the wolf's state");
            Assert.AreEqual(_night.HowlRefillSeconds, wolf.HowlSecondsLeft, 0.6f, "the refill clock does not match the howl's refill time");
        }

        [UnityTest]
        public IEnumerator Howl_EnemyWindingUp_LosesItsStrike()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(enemy.IsWindingUp, "the enemy never wound up beside the wolf");
            Assert.IsTrue(wolf.Howl(), "the howl did not start");
            deadline = Time.realtimeSinceStartup + 1f;
            while (!enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(enemy.IsAirborne, "the howl did not lift the enemy");
            Assert.IsFalse(enemy.IsWindingUp, "the enemy kept its windup in the air");
            deadline = Time.realtimeSinceStartup + 3f;
            while (enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(0f, _night.DamageTaken, "the strike landed through the howl");
        }

        [UnityTest]
        public IEnumerator Howl_PressedDuringABlow_GoesWhenTheBlowEnds()
        {
            var wolf = _night.Wolf;
            _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right, 1000f);
            wolf.Attack();
            Assert.IsFalse(wolf.Howl(), "the howl cut the blow");
            Assert.AreEqual(Wolf.WolfState.Blow, wolf.State, "the wolf left the blow");
            var deadline = Time.realtimeSinceStartup + 1f;
            while (wolf.State == Wolf.WolfState.Blow && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(Wolf.WolfState.Howl, wolf.State, "the held howl did not go when the blow ended");
        }

        [UnityTest]
        public IEnumerator Howl_ThenABlow_JugglesEveryEnemyTheArcReaches()
        {
            var wolf = _night.Wolf;
            Vector2 at = wolf.transform.position;
            var first = _night.SpawnEnemyAt(at + new Vector2(1f, 0.3f), 1000f);
            var second = _night.SpawnEnemyAt(at + new Vector2(1f, -0.3f), 1000f);
            Assert.AreEqual(2, _night.ResolveHowl(at), "the howl did not lift both enemies");
            Assert.IsTrue(first.IsAirborne && second.IsAirborne, "a lifted enemy is not in the air");
            var before = first.Health;
            _night.ResolveBlow(0, at, Vector2.right);
            Assert.AreEqual(1, first.AirHits, "the blow did not count as an air hit on the first enemy");
            Assert.AreEqual(1, second.AirHits, "the blow did not count as an air hit on the second enemy");
            Assert.AreEqual(_night.ChainDamage(0) * 1.1f, before - first.Health, 0.001f, "the air hit did not pay the juggle bonus");
            yield return null;
        }
    }
}
