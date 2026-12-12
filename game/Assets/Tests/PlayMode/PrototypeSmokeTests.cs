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
            Assert.AreEqual(4, recruits.Length, "starting army size");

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
            Assert.AreEqual(2, CountInWorld<Recruit>(), "both fallen recruits left the army");

            TimeControl.Arbiter.BaseScale = 8f;
            var deadline = Time.realtimeSinceStartup + 60f;
            while (!game.IsPaused && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(game.IsPaused, "no level-up within 60 seconds of real time");
            Assert.IsFalse(game.Leader.IsDead, "the leader died before the first level-up");
            Assert.IsFalse(game.DayOver, "the day ended before the first level-up");
            Assert.IsFalse(game.GameOver, "the Carroccio fell before the first level-up");
        }

        [UnityTest]
        public IEnumerator Commander_Falls_IsCarriedToTheCarroccioAndGetsUpWounded()
        {
            yield return FreshRun();
            var game = _game;
            var cart = game.Carroccio;
            Assert.IsTrue(cart != null, "the run has a Carroccio");
            game.Leader.transform.position = (Vector2)cart.transform.position + new Vector2(6f, 0f);
            yield return null;
            game.Leader.TakeDamage(1e6f);
            Assert.IsTrue(game.CommanderDown, "the commander did not go down");
            Assert.IsFalse(game.GameOver, "the commander falling ended the run");
            var rest = (Vector2)cart.transform.position + new Vector2(0f, -1.3f);
            TimeControl.Arbiter.BaseScale = 4f;
            var deadline = Time.realtimeSinceStartup + 20f;
            var restingFor = 0f;
            while (game.CommanderDown && Time.realtimeSinceStartup < deadline)
            {
                Pump();
                yield return null;
                if (Vector2.Distance(game.Leader.transform.position, rest) <= 0.05f)
                {
                    restingFor += Time.deltaTime;
                }
            }
            Assert.IsFalse(game.CommanderDown, "the commander did not get up");
            Assert.IsFalse(game.GameOver, "the run ended while the commander was down");
            Assert.GreaterOrEqual(restingFor, 9.95f, "the count of ten did not start when he reached the Carroccio");
            Assert.Less(Vector2.Distance(game.Leader.transform.position, cart.transform.position), 2f, "the commander got up away from the Carroccio");
            Assert.That(game.Leader.Health, Is.GreaterThan(0f).And.LessThanOrEqualTo(16f), "the commander did not get up wounded");
            game.Leader.TakeDamage(1e6f);
            Assert.IsFalse(game.Leader.IsDead, "the commander could be struck down the moment he got up");
        }

        [UnityTest]
        public IEnumerator Commander_DownBesideTheAtalaia_CannotRelightIt()
        {
            yield return FreshRun();
            var game = _game;
            var atalaia = game.Atalaia;
            game.Carroccio.transform.position = atalaia.Position + new Vector2(0f, 1.3f);
            game.Leader.transform.position = atalaia.Position + new Vector2(2f, 0f);
            yield return null;
            game.Leader.TakeDamage(1e6f);
            TimeControl.Arbiter.BaseScale = 4f;
            var elapsed = 0f;
            while (elapsed < 6f)
            {
                Pump();
                yield return null;
                elapsed += Time.deltaTime;
            }
            Assert.IsTrue(game.CommanderDown, "the commander got up before six seconds");
            Assert.Less(Vector2.Distance(game.Leader.transform.position, atalaia.Position), 0.1f, "the commander was not carried to the Atalaia's side");
            Assert.IsFalse(atalaia.IsLit, "a fallen commander relit the Atalaia");
            Assert.AreEqual(0f, atalaia.Progress, "a fallen commander filled the Atalaia's relight");
        }

        [UnityTest]
        public IEnumerator Carroccio_InsideTheLitCircle_IsMended()
        {
            yield return FreshRun();
            var game = _game;
            yield return LightAtalaia();
            var cart = game.Carroccio;
            cart.transform.position = game.Atalaia.Position + new Vector2(0f, 1.5f);
            cart.TakeDamage(40f);
            var hurt = cart.Health;
            var elapsed = 0f;
            while (elapsed < 2f)
            {
                game.Leader.transform.position = game.Atalaia.Position;
                Pump();
                yield return null;
                elapsed += Time.deltaTime;
            }
            Assert.Greater(cart.Health, hurt, "the lit circle did not mend the Carroccio");
        }

        [UnityTest]
        public IEnumerator Horde_ChasesTheNearerOfTheCommanderAndTheCarroccio()
        {
            yield return FreshRun();
            var game = _game;
            foreach (var recruit in GameObject.Find("World").GetComponentsInChildren<Recruit>())
            {
                recruit.TakeDamage(999f);
            }
            Vector2 cart = game.Carroccio.transform.position;
            game.Leader.transform.position = cart + new Vector2(20f, 0f);
            var spot = cart + new Vector2(-6f, 0f);
            game.EmitFromNode(game.SpawnNode(spot, null));
            yield return null;
            var enemy = NearestEnemy(spot);
            Assert.IsTrue(ChasesTheCart(enemy), "an enemy nearer the Carroccio chased the commander");
            game.Leader.transform.position = enemy.Position + Vector2.up;
            yield return null;
            Assert.IsFalse(ChasesTheCart(enemy), "an enemy beside the commander chased the Carroccio");
            game.Leader.TakeDamage(1e6f);
            yield return null;
            Assert.IsTrue(ChasesTheCart(enemy), "an enemy went for the fallen commander");
        }

        [UnityTest]
        public IEnumerator Carroccio_Falls_LosesTheDay()
        {
            yield return FreshRun();
            var game = _game;
            game.Carroccio.TakeDamage(1e6f);
            Assert.IsTrue(game.Carroccio.IsDead, "the Carroccio did not fall");
            Assert.IsTrue(game.GameOver, "losing the Carroccio did not end the run");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "the run kept playing after the Carroccio fell");
        }

        [UnityTest]
        public IEnumerator Carroccio_HitTwiceInsideAQuarterSecond_TakesOnlyTheFirstHit()
        {
            yield return FreshRun();
            var cart = _game.Carroccio;
            cart.TakeDamage(1f);
            cart.TakeDamage(1e6f);
            Assert.IsFalse(cart.IsDead, "a second hit inside a quarter second landed");
            Assert.AreEqual(cart.MaxHealth - 1f, cart.Health, 0.001f, "the first hit did not land");
            yield return new WaitForSeconds(0.3f);
            cart.TakeDamage(1e6f);
            Assert.IsTrue(cart.IsDead, "a hit after a quarter second did not land");
        }

        [UnityTest]
        public IEnumerator Carroccio_CommanderWalksAway_FollowsAtHalfHisSpeedAndStopsShortOfHim()
        {
            yield return FreshRun();
            var game = _game;
            var cart = game.Carroccio.transform;
            game.Leader.transform.position = new Vector3(30f, 0f, 0f);
            yield return null;
            Vector2 start = cart.position;
            var elapsed = 0f;
            while (elapsed < 2f)
            {
                Pump();
                yield return null;
                elapsed += Time.deltaTime;
            }
            var speed = Vector2.Distance(cart.position, start) / elapsed;
            Assert.AreEqual(game.LeaderSpeed * 0.5f, speed, 0.25f, "the Carroccio did not follow at half the commander's speed");
            TimeControl.Arbiter.BaseScale = 8f;
            var deadline = Time.realtimeSinceStartup + 20f;
            while (Vector2.Distance(cart.position, game.Leader.transform.position) > 2.6f && Time.realtimeSinceStartup < deadline)
            {
                Pump();
                yield return null;
            }
            yield return null;
            Assert.AreEqual(2.5f, Vector2.Distance(cart.position, game.Leader.transform.position), 0.1f, "the Carroccio did not stop short of the commander");
        }

        [UnityTest]
        public IEnumerator Atalaia_CommanderStandsBesideIt_LightsCleansGroundAndDeliversATomado()
        {
            yield return FreshRun();
            var game = _game;
            var atalaia = game.Atalaia;
            Assert.IsTrue(atalaia != null, "the region has an Atalaia");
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

        [UnityTest]
        public IEnumerator Paladino_FallsFromTheArmy_ShrinksTheLightAroundTheCarroccio()
        {
            yield return FreshRun();
            var game = _game;
            Assert.AreEqual(4.6f, game.ArmyLightRadius, 0.001f, "one Paladino at the start lights 4.6 units");
            Vector2 cart = game.Carroccio.transform.position;
            var edge = cart + Vector2.left * 4.3f;
            Assert.IsTrue(game.IsLit(edge), "the light did not reach 4.3 units from the cart");
            foreach (var recruit in GameObject.Find("World").GetComponentsInChildren<Recruit>())
            {
                if (recruit.Kind == RecruitKind.Lantern)
                {
                    recruit.TakeDamage(999f);
                }
            }
            yield return null;
            Assert.AreEqual(4f, game.ArmyLightRadius, 0.001f, "the light did not shrink when the Paladino fell");
            Assert.IsFalse(game.IsLit(edge), "the light still reached 4.3 units without a Paladino");
        }

        [UnityTest]
        public IEnumerator Besteiro_TargetsBeyondTheLight_WaitUntilTheLightReachesThem()
        {
            yield return FreshRun();
            var game = _game;
            Vector2 cart = game.Carroccio.transform.position;
            var dark = cart + Vector2.left * (game.ArmyLightRadius + 5f);
            var mouth = game.SpawnNode(dark, null);
            game.EmitFromNode(mouth);
            yield return null;
            Assert.IsTrue(game.FindNearestHostile(dark, 0.5f) != null, "the mouth beyond the light is no target at all");
            Assert.IsTrue(game.FindNearestLitHostile(dark, 0.5f) == null, "a crossbow can aim at a mouth beyond the light");
            var enemy = NearestEnemy(dark);
            Assert.GreaterOrEqual(enemy.HashIndex, 0, "the Enferrujado beyond the light is not in the hash");
            Assert.IsTrue(game.FindNearestLitHostile(enemy.Position, 0.5f) == null, "a crossbow can aim at an Enferrujado beyond the light");
            game.Leader.transform.position = dark + Vector2.right * 2.5f;
            game.Carroccio.transform.position = dark + Vector2.right * 1.5f;
            yield return null;
            Assert.AreSame(mouth, game.FindNearestLitHostile(dark, 0.5f), "the mouth stayed out of reach with the Carroccio beside it");
        }

        [UnityTest]
        public IEnumerator Horde_BeyondTheLight_ShowsOnlyEmbers()
        {
            yield return FreshRun();
            var game = _game;
            TimeControl.Arbiter.BaseScale = 4f;
            var deadline = Time.realtimeSinceStartup + 20f;
            var seen = 0;
            while (seen == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                Pump();
                Vector2 cart = game.Carroccio.transform.position;
                var reach = game.ArmyLightRadius + 1f;
                foreach (var enemy in GameObject.Find("World").GetComponentsInChildren<Enemy>())
                {
                    if (enemy.IsDead || enemy.IsTaken || (enemy.Position - cart).sqrMagnitude < reach * reach)
                    {
                        continue;
                    }
                    Assert.AreSame(Shapes.Embers, enemy.GetComponent<SpriteRenderer>().sprite, "an enemy beyond the light shows its body");
                    seen++;
                }
            }
            Assert.Greater(seen, 0, "no enemy came within 20 seconds");
        }

        [UnityTest]
        public IEnumerator Ember_LitThenPooled_ShowsItsBodyInsideTheLight()
        {
            yield return FreshRun();
            var game = _game;
            Vector2 cart = game.Carroccio.transform.position;
            var home = game.Leader.transform.position;
            var dark = cart + Vector2.left * (game.ArmyLightRadius + 5f);
            game.EmitFromNode(game.SpawnNode(dark, null));
            yield return null;
            var enemy = NearestEnemy(dark);
            var body = enemy.GetComponent<SpriteRenderer>();
            Assert.AreSame(Shapes.Embers, body.sprite, "an Enferrujado beyond the light shows its body");
            game.Leader.transform.position = enemy.Position + Vector2.right * 2.5f;
            game.Carroccio.transform.position = enemy.Position + Vector2.right * 1.5f;
            yield return null;
            Assert.AreNotSame(Shapes.Embers, body.sprite, "an Enferrujado stayed an ember inside the light");
            game.Leader.transform.position = home;
            game.Carroccio.transform.position = cart;
            yield return null;
            Assert.AreSame(Shapes.Embers, body.sprite, "an Enferrujado kept its body after the light left");
            enemy.TakeDamage(1e6f);
            yield return null;
            Assert.IsFalse(enemy.gameObject.activeSelf, "the dead Enferrujado was not pooled");
            var mouth = game.SpawnNode(cart + Vector2.left * 1.5f, null);
            for (var i = 0; i < 16 && !enemy.gameObject.activeSelf; i++)
            {
                game.EmitFromNode(mouth);
            }
            Assert.IsTrue(enemy.gameObject.activeSelf, "the pooled Enferrujado never came back out of a mouth");
            Assert.AreNotSame(Shapes.Embers, body.sprite, "a pooled ember came back dark inside the light");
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
            Assert.IsTrue(_game != null, "the Game object was not created on load");
            Assert.IsTrue(_game.Leader != null, "the leader was not spawned");
            _game.Restart();
            yield return null;
        }

        private bool ChasesTheCart(Enemy enemy)
        {
            var toCart = Vector2.Distance(enemy.Target, _game.Carroccio.transform.position);
            var toCommander = Vector2.Distance(enemy.Target, _game.Leader.transform.position);
            return toCart < toCommander;
        }

        private static Enemy NearestEnemy(Vector2 position)
        {
            Enemy best = null;
            var bestSqr = float.MaxValue;
            foreach (var enemy in GameObject.Find("World").GetComponentsInChildren<Enemy>())
            {
                var sqr = (enemy.Position - position).sqrMagnitude;
                if (!enemy.IsDead && sqr < bestSqr)
                {
                    best = enemy;
                    bestSqr = sqr;
                }
            }
            Assert.IsTrue(best != null, "no enemy came out of the mouth");
            return best;
        }

        private static int CountInWorld<T>() where T : Component
        {
            return GameObject.Find("World").GetComponentsInChildren<T>().Length;
        }
    }
}
