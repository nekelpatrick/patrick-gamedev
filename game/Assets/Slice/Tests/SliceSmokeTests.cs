using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Slice.Tests
{
    public sealed class SliceSmokeTests
    {
        [UnitySetUp]
        public IEnumerator LoadSlice()
        {
            SceneManager.LoadScene("Slice");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadSlice()
        {
            var slice = SceneManager.GetSceneByName("Slice");
            var empty = SceneManager.CreateScene("SliceTearDown");
            SceneManager.SetActiveScene(empty);
            if (slice.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(slice);
            }
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mouth_Open_SpawnsSkeletons()
        {
            yield return new WaitForSeconds(4f);
            var game = SliceGame.Instance;
            Assert.That(game.BlightAlive, Is.GreaterThan(0));
            Assert.That(game.Hero.IsDead, Is.False);
            Assert.That(game.State, Is.EqualTo(SliceState.Playing));
        }

        [UnityTest]
        public IEnumerator Mouth_Destroyed_WinsAndClearsSkeletons()
        {
            yield return new WaitForSeconds(1f);
            var game = SliceGame.Instance;
            game.Mouth.TakeHit(1000000f);
            yield return null;
            Assert.That(game.State, Is.EqualTo(SliceState.Won));
            Assert.That(game.BlightAlive, Is.EqualTo(0));
            Assert.That(game.Mouth.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator Hero_Killed_LosesRun()
        {
            var game = SliceGame.Instance;
            game.Hero.TakeHit(1000000f, game.Hero.Position + Vector3.forward, 0f);
            yield return null;
            Assert.That(game.State, Is.EqualTo(SliceState.Lost));
        }

        [UnityTest]
        public IEnumerator Pilot_ThirtySeconds_KillsSkeletonsAndHurtsMouth()
        {
            var game = SliceGame.Instance;
            game.Hero.GetComponent<HeroBrain>().SetPilot(true);
            yield return new WaitForSeconds(30f);
            Assert.That(game.Kills, Is.GreaterThan(3));
            Assert.That(game.Mouth.HealthFraction, Is.LessThan(1f));
        }
    }
}