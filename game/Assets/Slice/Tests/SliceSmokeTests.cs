using System.Collections;
using System.Collections.Generic;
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
            Random.InitState(1789);
            Time.captureDeltaTime = 1f / 60f;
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
            Time.captureDeltaTime = 0f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Mouth_Open_SpawnsUndead()
        {
            yield return new WaitForSeconds(4f);
            var game = SliceGame.Instance;
            Assert.That(game.BlightAlive, Is.GreaterThan(0));
            Assert.That(game.Hero.IsDead, Is.False);
            Assert.That(game.State, Is.EqualTo(SliceState.Playing));
        }

        [UnityTest]
        public IEnumerator Mouth_Destroyed_WinsAndClearsUndead()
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
            game.Hero.TakeHit(1000000f, game.Hero.Position + Vector3.forward, 0f, 1f);
            yield return null;
            Assert.That(game.State, Is.EqualTo(SliceState.Lost));
        }

        [UnityTest]
        public IEnumerator HeroStrike_WithLunge_StepsTowardAim()
        {
            var game = SliceGame.Instance;
            var hero = game.Hero;
            var step = game.Tuning.Combo(0);
            var start = hero.Position;
            Assert.That(hero.TryAttack(Vector3.forward, step, 0, step.Lunge), Is.True);
            yield return new WaitForSeconds(step.AttackTime);
            var moved = hero.Position - start;
            moved.y = 0f;
            Assert.That(Vector3.Dot(moved, Vector3.forward), Is.GreaterThan(step.Lunge * 0.6f));
        }

        [UnityTest]
        public IEnumerator HeroStrike_ThirdInCombo_SwingsHeavyWithMoreDamage()
        {
            yield return null;
            var game = SliceGame.Instance;
            var hero = game.Hero;
            var light = game.Tuning.Combo(0);
            var heavy = game.Tuning.Combo(2);
            Assert.That(hero.TryAttack(Vector3.forward, heavy, 2, 0f), Is.True);
            Assert.That(hero.SwingHeavy, Is.True);
            Assert.That(hero.SwingDamage, Is.EqualTo(heavy.Damage));
            Assert.That(heavy.Damage, Is.GreaterThan(light.Damage));
        }

        [UnityTest]
        public IEnumerator UndeadStrike_DuringWindup_GlowsBeforeTheBlow()
        {
            Unit striker = null;
            var deadline = Time.time + 5f;
            while (striker == null && Time.time < deadline)
            {
                yield return null;
                foreach (var unit in Object.FindObjectsByType<Unit>())
                {
                    if (unit.Faction == Faction.Blight && !unit.IsDead && unit.CanAct && unit.TryAttack(Vector3.forward))
                    {
                        striker = unit;
                        break;
                    }
                }
            }
            Assert.That(striker, Is.Not.Null);
            yield return new WaitForSeconds(striker.Stats.HitAt * 0.6f);
            var block = new MaterialPropertyBlock();
            striker.GetComponentInChildren<Renderer>().GetPropertyBlock(block);
            Assert.That(block.GetColor("_EmissionColor").r, Is.GreaterThan(0.05f));
        }

        [UnityTest]
        public IEnumerator Sound_SceneLoaded_EveryBankHasClipsAndLoopsPlay()
        {
            yield return null;
            var sound = Object.FindAnyObjectByType<SliceSound>();
            Assert.That(sound, Is.Not.Null);
            Assert.That(sound.EmptyBanks, Is.EqualTo(0));
            Assert.That(sound.LoopsPlaying, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator Sound_HeroStrikesUndead_PlaysSwingAndHit()
        {
            var game = SliceGame.Instance;
            var sound = Object.FindAnyObjectByType<SliceSound>();
            Unit target = null;
            var deadline = Time.time + 8f;
            while (target == null && Time.time < deadline)
            {
                yield return null;
                foreach (var unit in Object.FindObjectsByType<Unit>())
                {
                    if (unit.Faction == Faction.Blight && !unit.IsDead && unit.CanAct)
                    {
                        target = unit;
                        break;
                    }
                }
            }
            Assert.That(target, Is.Not.Null);
            var aim = target.Position - game.Hero.Position;
            aim.y = 0f;
            var body = game.Hero.GetComponent<CharacterController>();
            body.enabled = false;
            game.Hero.transform.position = target.Position - aim.normalized * 1.2f;
            body.enabled = true;
            var before = sound.Played;
            var step = game.Tuning.Combo(0);
            Assert.That(game.Hero.TryAttack(aim, step, 0, 0f), Is.True);
            Assert.That(sound.Played, Is.GreaterThan(before));
            game.ResolveMelee(game.Hero, aim.normalized);
            Assert.That(sound.Played, Is.GreaterThanOrEqualTo(before + 2));
        }

        [UnityTest]
        public IEnumerator Spawn_EveryPooledUnitIsACorpse_RecyclesTheOldestCorpse()
        {
            yield return null;
            var game = SliceGame.Instance;
            var blight = game.Allies(Faction.Blight);
            var spot = game.Mouth.Position + Vector3.back * (game.Mouth.Radius + 3f);
            var killed = new List<Unit>();
            var recycled = 0;
            KillAll(blight, killed);
            for (var round = 0; round < game.Tuning.PoolSize + 8; round++)
            {
                var oldest = killed.Find(unit => unit.IsDead && unit.gameObject.activeSelf);
                Assert.That(game.TrySpawnUndead(spot, Quaternion.identity, 0f), Is.True, "spawn " + round);
                var spawned = blight[blight.Count - 1];
                if (killed.Contains(spawned))
                {
                    recycled++;
                    Assert.That(spawned, Is.SameAs(oldest), "round " + round + " reused a newer corpse");
                }
                KillAll(blight, killed);
            }
            Assert.That(recycled, Is.GreaterThan(0));
            Assert.That(game.TrySpawnUndead(spot, Quaternion.identity, 0f), Is.True);
            Assert.That(game.BlightAlive, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Corpse_FinishesSinking_ReturnsToThePoolFirst()
        {
            yield return null;
            var game = SliceGame.Instance;
            var blight = game.Allies(Faction.Blight);
            var spot = game.Mouth.Position + Vector3.back * (game.Mouth.Radius + 3f);
            Assert.That(game.TrySpawnUndead(spot, Quaternion.identity, 0f), Is.True);
            var unit = blight[blight.Count - 1];
            unit.Die();
            var deadline = Time.time + game.Tuning.CorpseSinkDelay + game.Tuning.CorpseSinkTime + 1f;
            while (unit.gameObject.activeSelf && Time.time < deadline)
            {
                yield return null;
            }
            Assert.That(unit.gameObject.activeSelf, Is.False);
            KillAll(blight, null);
            Assert.That(game.TrySpawnUndead(spot, Quaternion.identity, 0f), Is.True);
            Assert.That(blight[blight.Count - 1], Is.SameAs(unit));
        }

        private static void KillAll(List<Unit> blight, List<Unit> killed)
        {
            for (var i = blight.Count - 1; i >= 0; i--)
            {
                if (i >= blight.Count)
                {
                    continue;
                }
                var unit = blight[i];
                unit.Die();
                if (killed != null)
                {
                    killed.Remove(unit);
                    killed.Add(unit);
                }
            }
        }

        [UnityTest]
        public IEnumerator Soldier_UndeadWithinReach_StrikesIt()
        {
            var game = SliceGame.Instance;
            Unit undead = null;
            var deadline = Time.time + 6f;
            while (undead == null && Time.time < deadline)
            {
                yield return null;
                foreach (var unit in game.Allies(Faction.Blight))
                {
                    if (unit.CanAct)
                    {
                        undead = unit;
                        break;
                    }
                }
            }
            Assert.That(undead, Is.Not.Null);
            var soldier = Object.FindAnyObjectByType<SoldierBrain>().GetComponent<Unit>();
            var body = undead.GetComponent<CharacterController>();
            body.enabled = false;
            undead.transform.position = soldier.Position + soldier.Forward * soldier.Stats.Range * 0.7f;
            body.enabled = true;
            deadline = Time.time + 3f;
            while (!undead.IsDead && undead.HealthFraction >= 1f && Time.time < deadline)
            {
                yield return null;
            }
            Assert.That(undead.IsDead || undead.HealthFraction < 1f, Is.True);
        }

        [UnityTest]
        public IEnumerator Soldier_Killed_LeavesTheCount()
        {
            yield return null;
            var game = SliceGame.Instance;
            var before = game.SoldiersAlive;
            Assert.That(before, Is.GreaterThan(0));
            var soldier = Object.FindAnyObjectByType<SoldierBrain>().GetComponent<Unit>();
            soldier.TakeHit(1000000f, soldier.Position + Vector3.forward, 0f, 1f);
            yield return null;
            Assert.That(soldier.IsDead, Is.True);
            Assert.That(game.SoldiersAlive, Is.EqualTo(before - 1));
            Assert.That(game.Allies(Faction.Order).Contains(soldier), Is.False);
        }

        [UnityTest]
        public IEnumerator Pilot_ThirtySeconds_KillsUndeadAndHurtsMouth()
        {
            var game = SliceGame.Instance;
            game.Hero.GetComponent<HeroBrain>().SetPilot(true);
            var end = Time.time + 30f;
            while (Time.time < end)
            {
                Assert.That(game.State, Is.EqualTo(SliceState.Playing), "run ended early at " + Time.time);
                yield return null;
            }
            Assert.That(game.Hero.IsDead, Is.False);
            Assert.That(game.Kills, Is.GreaterThan(3));
            Assert.That(game.Mouth.HealthFraction, Is.LessThan(1f));
        }
    }
}