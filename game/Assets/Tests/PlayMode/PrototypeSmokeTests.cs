using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class PrototypeSmokeTests
    {
        private GameController _game;

        [TearDown]
        public void RestoreTimeScale()
        {
            TimeControl.Arbiter.Reset();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Prototype_PlayFromBoot_TurnsRecruitsOnlyOnCorruptedGroundAndReachesLevelUp()
        {
            yield return FreshRun();
            var game = _game;
            var recruits = GameObject.Find("World").GetComponentsInChildren<Recruit>();
            Assert.AreEqual(3, recruits.Length, "starting army size");

            var enemiesBefore = CountInWorld<Enemy>();
            Assert.IsFalse(game.IsCorrupted(recruits[0].transform.position), "the start area is clean");
            recruits[0].TakeDamage(999f);
            Assert.AreEqual(enemiesBefore, CountInWorld<Enemy>(), "a recruit that dies on clean ground does not turn");

            Vector2 spot = recruits[1].transform.position;
            game.SpawnNode(spot, null);
            Assert.IsTrue(game.IsCorrupted(spot), "ground around a dark heart is corrupted");
            recruits[1].TakeDamage(999f);
            Assert.AreEqual(enemiesBefore + 1, CountInWorld<Enemy>(), "a recruit that dies on corrupted ground turns");
            Assert.AreEqual(1, game.TakenCount, "the turned recruit is counted as taken");
            yield return null;
            Assert.AreEqual(1, CountInWorld<Recruit>(), "both fallen recruits left the army");

            TimeControl.Arbiter.BaseScale = 8f;
            var deadline = Time.realtimeSinceStartup + 60f;
            while (!game.IsPaused && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(game.IsPaused, "no level-up within 60 seconds of real time");
            Assert.IsFalse(game.Leader.IsDead, "the leader died before the first level-up");
            Assert.IsFalse(game.DayOver, "the day ended before the first level-up");
        }

        [UnityTest]
        public IEnumerator Atalaia_CommanderStandsBesideIt_LightsCleansGroundAndDeliversATomado()
        {
            yield return FreshRun();
            var game = _game;
            var atalaia = game.Atalaia;
            Assert.IsNotNull(atalaia, "the region has an Atalaia");
            Assert.IsFalse(atalaia.IsLit, "the Atalaia starts dark");

            yield return LightAtalaia();
            var inside = atalaia.Position + Vector2.right * 2f;
            game.SpawnNode(inside, null);
            Assert.IsFalse(game.IsCorrupted(inside), "ground inside a lit Atalaia stays clean");

            game.DeliverChance = 1f;
            var away = atalaia.Position + Vector2.down * 9f;
            var recruit = GameObject.Find("World").GetComponentInChildren<Recruit>();
            recruit.transform.position = away;
            game.SpawnNode(away, null);
            Assert.IsTrue(game.IsCorrupted(away), "ground around a mouth outside the light is corrupted");
            var delivered = game.DeliveredCount;
            recruit.TakeDamage(999f);
            Assert.AreEqual(1, game.TakenCount, "a recruit that dies on rust rises as a Tomado");

            var deadline = Time.realtimeSinceStartup + 30f;
            while (game.DeliveredCount == delivered && Time.realtimeSinceStartup < deadline)
            {
                game.Leader.transform.position = atalaia.Position;
                Pump();
                yield return null;
            }
            Assert.AreEqual(delivered + 1, game.DeliveredCount, "the Tomado was not delivered inside the lit circle");
        }

        [UnityTest]
        public IEnumerator Day_VesperasRingsWithTheRegionUnclean_EndsTheDayLost()
        {
            yield return FreshRun();
            for (var hour = 0; hour < 5; hour++)
            {
                _game.AdvanceHour();
            }
            yield return null;
            Assert.IsTrue(_game.DayOver, "the Vésperas bell did not end the day");
            Assert.IsFalse(_game.RegionWon, "a day with a dark Atalaia was won");
        }

        [UnityTest]
        public IEnumerator Region_AtalaiaLitAndEveryMouthClosed_WinsTheDay()
        {
            yield return FreshRun();
            var game = _game;
            yield return LightAtalaia();
            game.AdvanceHour();
            game.AdvanceHour();
            Assert.AreEqual(2, game.Hour, "two bells lead to Terça");
            var far = game.Atalaia.Position + Vector2.up * 16f;
            while (game.MouthsToCome > 0)
            {
                game.SpawnNode(far, null);
            }
            foreach (var node in GameObject.Find("World").GetComponentsInChildren<CorruptionNode>())
            {
                node.TakeDamage(1e6f);
            }
            var deadline = Time.realtimeSinceStartup + 20f;
            while (!game.DayOver && Time.realtimeSinceStartup < deadline)
            {
                game.Leader.transform.position = game.Atalaia.Position;
                Pump();
                yield return null;
            }
            Assert.IsTrue(game.RegionWon, "a lit Atalaia with every mouth closed did not win the region");
            Assert.IsTrue(game.DayOver, "the won day did not end");
        }

        [UnityTest]
        public IEnumerator Recruit_HitTwiceInsideHalfASecond_TakesOnlyTheFirstHit()
        {
            yield return FreshRun();
            var recruit = GameObject.Find("World").GetComponentInChildren<Recruit>();
            recruit.TakeDamage(1f);
            recruit.TakeDamage(999f);
            Assert.IsFalse(recruit.IsDead, "a second hit inside half a second landed");
            yield return new WaitForSeconds(0.6f);
            recruit.TakeDamage(999f);
            Assert.IsTrue(recruit.IsDead, "a hit after half a second did not land");
        }

        [UnityTest]
        public IEnumerator Recruit_FallsOnOpenFieldOrInTheLight_LeavesABodyCountedWhereItFell()
        {
            yield return FreshRun();
            var game = _game;
            var recruits = GameObject.Find("World").GetComponentsInChildren<Recruit>();
            recruits[0].TakeDamage(999f);
            Assert.AreEqual(1, game.FieldBodies, "a recruit who falls on open field leaves a body there");
            yield return LightAtalaia();
            var deadline = Time.realtimeSinceStartup + 2f;
            while (!recruits[1].IsDead && Time.realtimeSinceStartup < deadline)
            {
                recruits[1].transform.position = game.Atalaia.Position;
                recruits[1].TakeDamage(999f);
                yield return null;
            }
            Assert.AreEqual(1, game.RestingBodies, "a recruit who falls in the lit circle rests in the light");
            Assert.AreEqual(1, game.FieldBodies, "the body on open field stays on the field");
        }

        [UnityTest]
        public IEnumerator Bolts_AfterTheyLand_GoBackToThePoolAndFlyAgain()
        {
            yield return FreshRun();
            var game = _game;
            foreach (var recruit in GameObject.Find("World").GetComponentsInChildren<Recruit>())
            {
                recruit.TakeDamage(999f);
            }
            yield return null;
            Vector2 from = game.Leader.transform.position;
            var target = game.SpawnNode(from + Vector2.right * 3f, null);
            for (var shot = 0; shot < 2; shot++)
            {
                game.FireBolt(from, target, 0.01f);
                Assert.AreEqual(0, game.PooledBolts, "the fired bolt is still counted in the pool");
                Assert.IsNotNull(GameObject.Find("World").GetComponentInChildren<Bolt>(), "the fired bolt is not active");
                var flight = 0f;
                while (game.PooledBolts == 0 && flight < 3f)
                {
                    yield return null;
                    flight += Time.deltaTime;
                }
                Assert.AreEqual(1, game.PooledBolts, "the bolt did not go back to the pool");
                Assert.Less(flight, 1.5f, "the bolt ran out its lifetime instead of landing");
            }
            Assert.AreEqual(1, GameObject.Find("World").GetComponentsInChildren<Bolt>(true).Length, "a second bolt object was created");
        }

        [Test]
        public void Sparks_DroppedBeyondTheMagnet_WaitUntilTheCommanderComesNear()
        {
            var root = new GameObject("SparkTest");
            var renderers = new SpriteRenderer[4];
            for (var i = 0; i < renderers.Length; i++)
            {
                var child = new GameObject("Spark");
                child.transform.SetParent(root.transform, false);
                renderers[i] = child.AddComponent<SpriteRenderer>();
            }
            var field = new SparkField(renderers, 3f);
            field.Burst(Vector2.zero, 2, 2);
            var collected = 0;
            for (var frame = 0; frame < 300; frame++)
            {
                collected += field.Step(1f / 60f, new Vector2(10f, 0f));
            }
            Assert.AreEqual(0, collected, "sparks flew to a commander ten units away");
            Assert.AreEqual(2, field.Count, "the sparks did not wait on the ground");
            for (var frame = 0; frame < 120; frame++)
            {
                collected += field.Step(1f / 60f, new Vector2(1f, 0f));
            }
            Assert.AreEqual(2, collected, "the sparks did not reach the commander inside the magnet");
            Object.Destroy(root);
        }

        private IEnumerator LightAtalaia()
        {
            TimeControl.Arbiter.BaseScale = 4f;
            var deadline = Time.realtimeSinceStartup + 20f;
            while (!_game.Atalaia.IsLit && Time.realtimeSinceStartup < deadline)
            {
                _game.Leader.transform.position = _game.Atalaia.Position;
                Pump();
                yield return null;
            }
            Assert.IsTrue(_game.Atalaia.IsLit, "the Atalaia did not light with the commander beside it");
        }

        private void Pump()
        {
            if (_game.LevelUpPending)
            {
                _game.ChooseRecruit(RecruitKind.Melee);
            }
        }

        private IEnumerator FreshRun()
        {
            _game = null;
            for (var frame = 0; frame < 60 && (_game == null || _game.Leader == null); frame++)
            {
                yield return null;
                var gameObject = GameObject.Find("Game");
                if (gameObject != null)
                {
                    _game = gameObject.GetComponent<GameController>();
                }
            }
            Assert.IsNotNull(_game, "the Game object was not created on load");
            Assert.IsNotNull(_game.Leader, "the leader was not spawned");
            _game.Restart();
            yield return null;
        }

        private static int CountInWorld<T>() where T : Component
        {
            return GameObject.Find("World").GetComponentsInChildren<T>().Length;
        }
    }
}
