using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class NightLightSmokeTests
    {
        private const float FrameCap = 0.05f;
        private const int DayDead = 3;

        private NightController _night;
        private float _maxDeltaTime;

        [UnitySetUp]
        public IEnumerator BeginTheNight()
        {
            _maxDeltaTime = Time.maximumDeltaTime;
            Time.maximumDeltaTime = FrameCap;
            yield return null;
            _night = NightController.Begin(DayDead);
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

        [Test]
        public void RisenLine_CountsTheDeadInPortuguese()
        {
            Assert.AreEqual("Nenhum morto se levantou no campo.", Theme.RisenLine(0));
            Assert.AreEqual("Um morto se levantou no campo.", Theme.RisenLine(1));
            Assert.AreEqual("4 mortos se levantaram no campo.", Theme.RisenLine(4));
        }

        [UnityTest]
        public IEnumerator Matinas_DayLeftDead_SaysHowManyRoseAndCountsNoKills()
        {
            Assert.AreEqual(DayDead, _night.FieldDead, "the night lost the day's dead");
            _night.AdvanceToMatinas();
            yield return null;
            StringAssert.Contains(Theme.RisenLine(DayDead), _night.EndText);
            StringAssert.DoesNotContain("abatidos", _night.EndText);
        }

        [UnityTest]
        public IEnumerator CampMarker_FarFromCamp_PointsToTheLightAndHidesNearIt()
        {
            yield return null;
            Assert.IsTrue(_night.CampMarkerShown, "no arrow points to the camp's light");
            _night.Wolf.transform.position = _night.CampLight;
            var deadline = Time.realtimeSinceStartup + 3f;
            while (_night.CampMarkerShown && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(_night.CampMarkerShown, "the arrow stayed with the camp on screen");
        }

        [UnityTest]
        public IEnumerator Windup_Starts_ShowsTheRimPopsAndHoldsEmberUntilTheStrike()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(enemy.IsWindingUp, "the enemy never wound up beside the wolf");
            Assert.IsTrue(enemy.TellShown, "the windup opened with no rim");
            Assert.AreEqual(1.25f, enemy.BodyScale, 0.001f, "the windup did not pop");
            Assert.AreEqual(Theme.EmberEyeColor, enemy.BodyColor, "the windup is not ember");
            while (enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(enemy.TellShown, "the rim outlived the windup");
            Assert.AreEqual(1f, enemy.BodyScale, 0.001f, "the body kept its pop after the strike");
        }

        [UnityTest]
        public IEnumerator Windup_CutByABlow_EndsTheTell()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(enemy.IsWindingUp, "the enemy never wound up beside the wolf");
            wolf.Attack();
            while (enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(1, _night.ComboCount, "the blow never landed");
            Assert.IsFalse(enemy.TellShown, "the rim stayed after the blow");
            Assert.AreEqual(1f, enemy.BodyScale, 0.001f, "the body kept its pop after the blow");
        }
    }
}
