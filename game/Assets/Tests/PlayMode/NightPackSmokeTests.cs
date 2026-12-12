using System.Collections;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Prototype.Tests
{
    public class NightPackSmokeTests
    {
        private const float FrameCap = 0.05f;
        private const float BesideTheMouth = 0.6f;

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
        public IEnumerator SpitNow_WolfFarFromTheMouths_MouthsGlowThenSpitAPackEachAndSpareHim()
        {
            _night.Wolf.transform.position = Vector3.zero;
            _night.SpitNow();
            Assert.IsTrue(_night.MouthsWindingUp, "the mouths did not wind up");
            Assert.AreEqual(0, _night.EnemyCount, "a pack came before the windup ended");
            var deadline = Time.realtimeSinceStartup + _night.MouthWindupSeconds + 2f;
            while (_night.MouthWindupLeft > _night.MouthWindupSeconds * 0.5f && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(_night.MouthsWindingUp, "the windup ended before its second half");
            Assert.Greater(_night.MouthColor(0).g, Theme.NodeDimColor.g + 0.1f, "the mouth did not glow toward ember");
            yield return WaitForTheBurst();
            Assert.AreEqual(_night.MouthCount * _night.PackSize, _night.EnemyCount, "each mouth did not spit one pack");
            Assert.AreEqual(Theme.NodeDimColor, _night.MouthColor(0), "the mouth kept its glow after the burst");
            Assert.AreEqual(0f, _night.DamageTaken, "a burst reached a wolf far from the mouths");
            Assert.AreEqual(Wolf.WolfState.Free, _night.Wolf.State, "a burst threw a wolf far from the mouths");
        }

        [UnityTest]
        public IEnumerator Burst_WolfBesideTheMouth_HurtsThrowsAndBreaksTheChain()
        {
            var wolf = _night.Wolf;
            var mouth = _night.MouthAt(0);
            wolf.transform.position = mouth + Vector2.right * BesideTheMouth;
            _night.SpawnEnemyAt((Vector2)wolf.transform.position + Vector2.right * 0.9f, 1000f);
            wolf.Attack();
            var deadline = Time.realtimeSinceStartup + 2f;
            while (_night.ComboCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(1, _night.ComboCount, "the blow never landed");
            _night.ClearHorde();
            _night.SpitNow();
            yield return WaitForTheBurst();
            Assert.AreEqual(_night.BurstDamage, _night.DamageTaken, 0.001f, "the burst did not hurt the wolf beside the mouth");
            Assert.AreEqual(0, _night.ComboCount, "the hit did not end the chain");
            Assert.AreEqual(1, _night.BestChain, "the break lost the best chain");
            Assert.AreEqual(Wolf.WolfState.Thrown, wolf.State, "the burst did not throw the wolf");
            deadline = Time.realtimeSinceStartup + _night.ThrowSeconds + 1f;
            while (wolf.State == Wolf.WolfState.Thrown && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(Wolf.WolfState.Free, wolf.State, "the wolf never landed from the throw");
            Assert.GreaterOrEqual(Vector2.Distance(wolf.transform.position, mouth), BesideTheMouth + _night.BurstThrow - 0.01f, "the throw fell short");
        }

        [UnityTest]
        public IEnumerator SpitNow_HordeNearTheCap_SpitsOnlyUpToIt()
        {
            var nearlyFull = _night.MaxAlive - 3;
            for (var i = 0; i < nearlyFull; i++)
            {
                _night.SpawnEnemyAt(new Vector2(0f, 20f + i), 1000f);
            }
            _night.SpitNow();
            yield return WaitForTheBurst();
            Assert.AreEqual(_night.MaxAlive, _night.EnemyCount, "the packs broke the cap");
        }

        private IEnumerator WaitForTheBurst()
        {
            var deadline = Time.realtimeSinceStartup + _night.MouthWindupSeconds + 2f;
            while (_night.MouthsWindingUp && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(_night.MouthsWindingUp, "the mouths never burst");
        }
    }
}
