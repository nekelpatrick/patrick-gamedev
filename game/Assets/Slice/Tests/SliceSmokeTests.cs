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