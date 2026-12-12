using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class NightSmokeTests
    {
        private NightController _night;

        [UnitySetUp]
        public IEnumerator BeginTheNight()
        {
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
            Assert.AreEqual(_night.EnemyDamage, _night.DamageTaken, 0.001f, "the strike did not land once");
            Assert.AreEqual(wolf.MaxHealth - _night.EnemyDamage, wolf.Health, 0.001f, "the strike took the wrong amount");
        }

        [UnityTest]
        public IEnumerator Enemy_HitDuringItsWindup_NeverLandsItsStrike()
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
            var until = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            Assert.AreEqual(0f, _night.DamageTaken, "the strike landed through the blow");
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
            Assert.AreEqual(string.Format(Theme.MatinasFormat, 1, _night.BestChain, Mathf.RoundToInt(_night.DamageTaken)), _night.EndText);
            Assert.AreEqual(0f, Time.timeScale, "the night kept running after Matinas");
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
            Assert.AreEqual(string.Format(Theme.WolfFellFormat, 0, 0, Mathf.RoundToInt(blow)), _night.EndText);
        }

        [UnityTest]
        public IEnumerator Night_FromTheDayAndBack_SwapsTheWorlds()
        {
            NightController.ReturnToDay();
            var deadline = Time.realtimeSinceStartup + 3f;
            while (GameObject.Find("World") == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            var day = GameObject.Find("Game");
            Assert.IsTrue(day != null, "the day did not come back");
            Assert.IsTrue(GameObject.Find(NightController.ObjectName) == null, "the night stayed after the day came back");
            Assert.IsTrue(GameObject.Find("World") != null, "the day built no world");
            day.GetComponent<GameController>().GoToNight();
            yield return null;
            Assert.IsTrue(GameObject.Find("Game") == null, "the day stayed after the night began");
            Assert.IsTrue(GameObject.Find("World") == null, "the day's world stayed after the night began");
            var night = GameObject.Find(NightController.ObjectName);
            Assert.IsTrue(night != null, "no night began");
            _night = night.GetComponent<NightController>();
            Assert.IsTrue(_night.Wolf != null, "the night has no wolf");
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
