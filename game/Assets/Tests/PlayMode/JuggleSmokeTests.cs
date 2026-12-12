using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class JuggleSmokeTests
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
        public IEnumerator Launcher_TwoEnemiesInReach_LiftsOnlyTheNearest()
        {
            var wolf = _night.Wolf;
            Vector2 at = wolf.transform.position;
            var near = _night.SpawnEnemyAt(at + Vector2.right * 0.9f, 1000f);
            var far = _night.SpawnEnemyAt(at + new Vector2(1.3f, 0.4f), 1000f);
            wolf.Launch();
            var deadline = Time.realtimeSinceStartup + 1f;
            while (!near.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(near.IsAirborne, "the nearest enemy never left the ground");
            Assert.IsFalse(far.IsAirborne, "the launcher lifted a second enemy");
        }

        [UnityTest]
        public IEnumerator Launcher_LeftAlone_TheEnemyComesDownAfterItsAirTime()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            wolf.Launch();
            var deadline = Time.realtimeSinceStartup + 1f;
            while (!enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            var liftedAt = Time.time;
            var highest = 0f;
            deadline = Time.realtimeSinceStartup + 3f;
            while (enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                highest = Mathf.Max(highest, enemy.Height);
                yield return null;
            }
            Assert.IsFalse(enemy.IsAirborne, "the enemy never came down");
            Assert.AreEqual(_night.LaunchAirSeconds, Time.time - liftedAt, 0.1f, "the enemy stayed up for the wrong time");
            Assert.Greater(highest, 0.5f, "the body never rose above its shadow");
            Assert.AreEqual(0f, enemy.Height, 0.0001f, "the body stayed above its shadow after landing");
        }

        [UnityTest]
        public IEnumerator Juggle_EachHitInTheAir_AddsTenPercentUpToNineHits()
        {
            var wolf = _night.Wolf;
            Vector2 at = wolf.transform.position;
            var enemy = _night.SpawnEnemyAt(at + Vector2.right * 0.9f, 1000f);
            _night.ResolveLaunch(at, Vector2.right);
            Assert.IsTrue(enemy.IsAirborne, "the launcher did not lift the enemy");
            var baseDamage = _night.ChainDamage(0);
            for (var hit = 1; hit <= 11; hit++)
            {
                var before = enemy.Health;
                _night.ResolveBlow(0, at, Vector2.right);
                var expected = baseDamage * (1f + 0.1f * Mathf.Min(hit, 9));
                Assert.AreEqual(expected, before - enemy.Health, 0.001f, "air hit " + hit + " dealt the wrong damage");
                Assert.IsTrue(enemy.IsAirborne, "air hit " + hit + " dropped the enemy");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Airborne_EnemyBesideTheWolf_NeverStrikes()
        {
            var wolf = _night.Wolf;
            Vector2 at = wolf.transform.position;
            var enemy = _night.SpawnEnemyAt(at + Vector2.right * 0.9f, 1000f);
            _night.ResolveLaunch(at, Vector2.right);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                Assert.IsFalse(enemy.IsWindingUp, "the enemy wound up in the air");
                yield return null;
            }
            Assert.AreEqual(0f, _night.DamageTaken, "the enemy struck from the air");
        }

        [UnityTest]
        public IEnumerator Launcher_PressedDuringABlow_GoesWhenTheBlowEnds()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right, 1000f);
            wolf.Attack();
            wolf.Launch();
            Assert.AreEqual(Wolf.WolfState.Blow, wolf.State, "the launcher cut the blow before it ended");
            var deadline = Time.realtimeSinceStartup + 1.5f;
            while (!enemy.IsAirborne && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(enemy.IsAirborne, "the held launcher never went");
            Assert.GreaterOrEqual(_night.ComboCount, 2, "the blow and the launcher did not both count");
        }
    }
}
