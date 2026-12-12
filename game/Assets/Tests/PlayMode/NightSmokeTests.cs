using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class NightSmokeTests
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
        public IEnumerator Chain_ThirdBlow_StaggersAndTheFirstTwoDoNot()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right, 1000f);
            var staggeredOn = -1;
            var deadline = Time.realtimeSinceStartup + 3f;
            while (staggeredOn < 0 && Time.realtimeSinceStartup < deadline)
            {
                wolf.Attack();
                yield return null;
                if (enemy.IsStaggered)
                {
                    staggeredOn = wolf.ChainIndex;
                }
            }
            Assert.AreEqual(2, staggeredOn, "the stagger came on the wrong blow of the chain");
            Assert.AreEqual(3, _night.ComboCount, "the counter missed a blow of the chain");
            Assert.AreEqual(3, _night.BestChain, "the best chain did not follow the counter");
        }

        [UnityTest]
        public IEnumerator Dash_TwoCharges_TheThirdWaitsForTheRefill()
        {
            var wolf = _night.Wolf;
            var start = wolf.transform.position;
            Assert.IsTrue(wolf.Dash(Vector2.right), "the first dash did not go");
            yield return UntilFree(wolf);
            Assert.AreEqual(start.x + _night.DashDistance, wolf.transform.position.x, 0.01f, "the dash did not cover its distance");
            Assert.IsTrue(wolf.Dash(Vector2.right), "the second dash did not go");
            yield return UntilFree(wolf);
            Assert.IsFalse(wolf.Dash(Vector2.right), "a third dash went with both charges spent");
            var deadline = Time.realtimeSinceStartup + _night.DashRefillSeconds + 1f;
            while (wolf.DashCharges == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(wolf.Dash(Vector2.right), "no charge came back after the refill");
        }

        [UnityTest]
        public IEnumerator Dash_HitMidDash_TakesNoDamage()
        {
            var wolf = _night.Wolf;
            Assert.IsTrue(wolf.Dash(Vector2.right), "the dash did not go");
            wolf.TakeHit(_night.EnemyDamage);
            Assert.AreEqual(wolf.MaxHealth, wolf.Health, 0.001f, "a hit landed on a dashing wolf");
            Assert.AreEqual(0f, _night.DamageTaken, "the night counted a hit on a dashing wolf");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Attack_PressedDuringADash_GoesWhenTheDashEnds()
        {
            var wolf = _night.Wolf;
            Assert.IsTrue(wolf.Dash(Vector2.right), "the dash did not go");
            wolf.Attack();
            Assert.AreEqual(Wolf.WolfState.Dash, wolf.State, "the attack cut the dash");
            var deadline = Time.realtimeSinceStartup + 1f;
            while (wolf.State == Wolf.WolfState.Dash && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(Wolf.WolfState.Blow, wolf.State, "the held attack did not go when the dash ended");
        }

        [UnityTest]
        public IEnumerator Dash_AfterABlowLands_CancelsTheRestOfTheBlow()
        {
            var wolf = _night.Wolf;
            _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right, 1000f);
            wolf.Attack();
            var deadline = Time.realtimeSinceStartup + 1f;
            while (_night.ComboCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(1, _night.ComboCount, "the blow never landed");
            Assert.AreEqual(Wolf.WolfState.Blow, wolf.State, "the blow ended before the dash could cut it");
            Assert.IsTrue(wolf.Dash(Vector2.up), "the dash did not cut the blow");
            Assert.AreEqual(Wolf.WolfState.Dash, wolf.State, "the wolf did not leave the blow");
        }

        [UnityTest]
        public IEnumerator Dash_PressedBeforeTheBlowLands_GoesWhenItLands()
        {
            var wolf = _night.Wolf;
            _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right, 1000f);
            wolf.Attack();
            Assert.IsFalse(wolf.Dash(Vector2.up), "the dash went before the blow landed");
            var deadline = Time.realtimeSinceStartup + 1f;
            while (wolf.State != Wolf.WolfState.Dash && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(Wolf.WolfState.Dash, wolf.State, "the held dash never went");
            Assert.AreEqual(1, _night.ComboCount, "the blow did not land before the dash");
        }

        [UnityTest]
        public IEnumerator Enemy_WindupLeftAlone_StrikesTheWolfOnce()
        {
            var wolf = _night.Wolf;
            _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (_night.DamageTaken <= 0f && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(_night.EnemyDamage, _night.DamageTaken, 0.001f, "the strike did not land");
            var until = Time.time + 1f;
            deadline = Time.realtimeSinceStartup + 3f;
            while (Time.time < until && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(_night.EnemyDamage, _night.DamageTaken, 0.001f, "the enemy struck again inside its cooldown");
            Assert.AreEqual(wolf.MaxHealth - _night.EnemyDamage, wolf.Health, 0.001f, "the strike took the wrong amount");
        }

        [UnityTest]
        public IEnumerator Enemy_HitDuringItsWindup_LosesTheWindup()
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
            deadline = Time.realtimeSinceStartup + 1f;
            while (_night.ComboCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(1, _night.ComboCount, "the blow never landed");
            Assert.IsFalse(enemy.IsWindingUp, "the blow did not cancel the windup");
            Assert.AreEqual(0f, _night.DamageTaken, "the strike landed through the blow");
        }

        [UnityTest]
        public IEnumerator Enemy_WolfLeavesTheReachDuringTheWindup_Misses()
        {
            var wolf = _night.Wolf;
            var enemy = _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(enemy.IsWindingUp, "the enemy never wound up beside the wolf");
            wolf.transform.position += Vector3.left * 2f;
            deadline = Time.realtimeSinceStartup + 2f;
            while (enemy.IsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(enemy.IsWindingUp, "the windup never ended");
            Assert.AreEqual(0f, _night.DamageTaken, "the strike reached a wolf that had left");
        }

        [UnityTest]
        public IEnumerator Matinas_Reached_EndsTheNightWithTheScoreAndPauses()
        {
            var wolf = _night.Wolf;
            _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right, 5f);
            var deadline = Time.realtimeSinceStartup + 2f;
            while (_night.Kills == 0 && Time.realtimeSinceStartup < deadline)
            {
                wolf.Attack();
                yield return null;
            }
            Assert.AreEqual(1, _night.Kills, "the wolf did not kill the enemy");
            _night.AdvanceToMatinas();
            yield return null;
            Assert.IsTrue(_night.IsOver, "the night did not end at Matinas");
            Assert.AreEqual(string.Format(Theme.MatinasFormat, Theme.RisenLine(0), _night.BestChain, Mathf.RoundToInt(_night.DamageTaken)), _night.EndText);
            Assert.IsTrue(TimeControl.Arbiter.IsPaused, "the night kept running after Matinas");
        }

        [UnityTest]
        public IEnumerator Wolf_HealthRunsOut_EndsTheNightFallen()
        {
            var wolf = _night.Wolf;
            var blow = wolf.MaxHealth + 1f;
            wolf.TakeHit(blow);
            yield return null;
            Assert.IsTrue(wolf.IsDead, "the wolf survived a blow larger than its health");
            Assert.IsTrue(_night.IsOver, "the night went on with the wolf down");
            Assert.AreEqual(string.Format(Theme.WolfFellFormat, Theme.RisenLine(0), 0, Mathf.RoundToInt(blow)), _night.EndText);
        }

        [UnityTest]
        public IEnumerator Night_FromTheDayAndBack_SwapsTheWorlds()
        {
            var oldNight = _night.gameObject;
            NightController.ReturnToDay();
            yield return null;
            var deadline = Time.realtimeSinceStartup + 3f;
            while (GameObject.Find("World") == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(oldNight == null, "the night stayed after the day came back");
            var day = GameObject.Find("Game");
            var dayWorld = GameObject.Find("World");
            Assert.IsTrue(day != null, "the day did not come back");
            Assert.IsTrue(dayWorld != null, "the day built no world");
            day.GetComponent<GameController>().GoToNight();
            yield return null;
            Assert.IsTrue(day == null, "the day stayed after the night began");
            Assert.IsTrue(dayWorld == null, "the day's world stayed after the night began");
            var night = GameObject.Find(NightController.ObjectName);
            Assert.IsTrue(night != null, "no night began");
            _night = night.GetComponent<NightController>();
            Assert.IsTrue(_night.Wolf != null, "the night has no wolf");
        }

        [UnityTest]
        public IEnumerator DayAndNight_SwappedThreeTimes_MakeNoNewClips()
        {
            var clips = 0;
            for (var cycle = 0; cycle < 3; cycle++)
            {
                NightController.ReturnToDay();
                yield return null;
                yield return null;
                _night = NightController.Begin();
                yield return null;
                yield return null;
                if (cycle == 0)
                {
                    clips = Resources.FindObjectsOfTypeAll<AudioClip>().Length;
                }
            }
            Assert.Greater(clips, 0, "the day and the night made no clips at all");
            Assert.AreEqual(clips, Resources.FindObjectsOfTypeAll<AudioClip>().Length, "swapping day and night made new clips");
        }

        private static IEnumerator UntilFree(Wolf wolf)
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (wolf.State != Wolf.WolfState.Free && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(Wolf.WolfState.Free, wolf.State, "the wolf never came out of its dash");
        }
    }
}
