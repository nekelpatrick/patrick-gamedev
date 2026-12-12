using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class PrototypeSmokeTests
    {
        [TearDown]
        public void RestoreTimeScale()
        {
            TimeControl.Arbiter.Reset();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Prototype_PlayFromBoot_TurnsRecruitsOnlyOnCorruptedGroundAndReachesLevelUp()
        {
            GameController game = null;
            for (var frame = 0; frame < 60 && (game == null || game.Leader == null); frame++)
            {
                yield return null;
                var gameObject = GameObject.Find("Game");
                if (gameObject != null)
                {
                    game = gameObject.GetComponent<GameController>();
                }
            }
            Assert.IsNotNull(game, "the Game object was not created on load");
            Assert.IsNotNull(game.Leader, "the leader was not spawned");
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
        }

        private static int CountInWorld<T>() where T : Component
        {
            return GameObject.Find("World").GetComponentsInChildren<T>().Length;
        }
    }
}
