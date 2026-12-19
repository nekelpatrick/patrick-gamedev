using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TechDemo.Tests
{
    public class LoopCutTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _made)
            {
                Object.DestroyImmediate(item);
            }
            _made.Clear();
        }

        [Test]
        public void Howl_KeyQ_DoesNothing()
        {
            var input = Rested();
            input.Press(Key.Q);
            AssertAtRest(input, "Q");
        }

        [Test]
        public void Howl_PadY_PicksTheSecondRecruitAndNeverHowls()
        {
            var input = Rested();
            input.Press(GamepadButton.North);
            Assert.AreEqual(1, input.Pick, "pad Y no longer picks the second recruit");
            Assert.IsFalse(input.Howl, "pad Y still howls");
            Assert.IsFalse(input.Attack);
            Assert.IsFalse(input.Dash);
            Assert.IsFalse(input.ToggleNight);
            Assert.IsTrue(input.UsingPad);
        }

        [Test]
        public void NightSwitch_KeyN_DoesNothing()
        {
            var input = Rested();
            input.Press(Key.N);
            AssertAtRest(input, "N");
        }

        [Test]
        public void NightSwitch_PadSelect_DoesNothing()
        {
            var input = Rested();
            input.Press(GamepadButton.Select);
            AssertAtRest(input, "pad Select");
        }

        [Test]
        public void Input_LoopKeys_KeepTheirBindings()
        {
            var input = Rested();
            input.Press(Key.Space);
            input.Press(Key.LeftShift);
            input.Press(Key.R);
            input.Press(Key.Enter);
            input.Press(Key.Digit2);
            input.Press(Key.Digit3);
            Assert.IsTrue(input.Attack, "Space no longer strikes");
            Assert.IsTrue(input.Dash, "Shift no longer dashes");
            Assert.IsTrue(input.Restart, "R no longer restarts");
            Assert.IsTrue(input.Confirm, "Enter no longer confirms");
            Assert.AreEqual(1, input.Pick, "the first digit pressed lost the pick");
            Assert.IsFalse(input.UsingPad, "a key counted as the pad");
            var pad = Rested();
            pad.Press(GamepadButton.South);
            pad.Press(GamepadButton.East);
            pad.Press(GamepadButton.Start);
            Assert.IsTrue(pad.Attack && pad.Confirm, "pad A no longer strikes and confirms");
            Assert.IsTrue(pad.Dash, "pad B no longer dashes");
            Assert.AreEqual(2, pad.Pick, "pad B no longer picks the third recruit");
            Assert.IsTrue(pad.Restart, "pad Start no longer restarts");
            pad.Press(GamepadButton.West);
            Assert.AreEqual(0, pad.Pick, "pad X no longer picks the first recruit");
        }

        [Test]
        public void DayNight_CutFromTheLoop_NeitherTimerNorKeyTurnsIt()
        {
            Assert.IsFalse(Switch<DemoGame>("_dayNight"), "the day and night switch is back in play");
            Assert.IsFalse(DemoGame.NightTurns(false, false, 10000f, 240f, 90f, true), "the day turned to night with the cycle cut");
            Assert.IsFalse(DemoGame.NightTurns(false, true, 10000f, 240f, 90f, true), "a forced night turned to day with the cycle cut");
            Assert.IsFalse(DemoGame.NightTurns(true, false, 239f, 240f, 90f, false), "the kept cycle fell early");
            Assert.IsTrue(DemoGame.NightTurns(true, false, 240f, 240f, 90f, false), "the kept cycle lost its dusk");
            Assert.IsTrue(DemoGame.NightTurns(true, true, 90f, 240f, 90f, false), "the kept cycle lost its dawn");
            Assert.IsTrue(DemoGame.NightTurns(true, false, 0f, 240f, 90f, true), "the kept cycle lost its key");
        }

        [Test]
        public void HeldVillager_CutFromTheLoop_SetupBuildsNothing()
        {
            Assert.IsFalse(Switch<CocoonSurvivor>("_inPlay"), "the held villager is back in play");
            var host = Host();
            var survivor = host.AddComponent<CocoonSurvivor>();
            survivor.Setup(null, null, null, null, host.transform, null, false);
            Assert.AreEqual(SurvivorStage.Gone, survivor.Stage, "a villager is held in the cocoon");
            Assert.IsFalse(survivor.Held);
            Assert.IsTrue(survivor.Man == null, "the villager card was built");
            Assert.IsTrue(survivor.Cocoon == null, "the cocoon was built");
            Assert.IsTrue(survivor.Rim == null, "the rim light was built");
            Assert.AreEqual(0, host.transform.childCount, "the cut villager left objects behind");
            Assert.AreEqual(0, survivor.Strike(Vector2.zero, Vector2.up, 3f, 140f, 30f), "a strike found a cocoon");
            Assert.IsFalse(survivor.NearHeld(Vector2.zero, 100f, out _), "the commander still turns to a cocoon");
        }

        [Test]
        public void DodgeCounter_CutFromTheLoop_ADodgeCountsButArmsNoCounter()
        {
            Assert.IsFalse(Switch<CommanderControl>("_dodgeCounter"), "the dodge counter and its slow motion are back in play");
            Assert.IsFalse(Switch<DemoGame>("_dodgeLesson"), "the dodge lesson is back in play");
            var dodge = new DodgeWindow(0.22f, 0f);
            dodge.Open(5f);
            Assert.IsTrue(dodge.TryDodge(5.1f), "the dash no longer dodges a marked blow");
            Assert.AreEqual(1, dodge.Dodges);
            Assert.IsFalse(dodge.CounterReady(5.1f), "a dodge armed the counter");
            Assert.IsFalse(dodge.TakeCounter(5.2f), "the strike after a dodge was the counter");
        }

        [Test]
        public void Heralds_CutFromTheLoop_SwitchedOffWithTheirWavesKept()
        {
            Assert.IsFalse(Switch<DemoGame>("_heralds"), "the heralds are back in play");
            var data = new SerializedObject(Host().AddComponent<DemoGame>());
            Assert.AreEqual(2, data.FindProperty("_heraldWave").GetArrayElementAtIndex(0).intValue, "the Campos herald's wave was lost");
            Assert.AreEqual((int)UnitKind.Fundidor, data.FindProperty("_heraldKind").GetArrayElementAtIndex(0).intValue);
        }

        [Test]
        public void MouthHealth_GrandMouth_NoWeakerThanTheAldeiaMouth()
        {
            var health = new SerializedObject(Host().AddComponent<DemoGame>()).FindProperty("_mouthMaxHealth");
            Assert.AreEqual(3, health.arraySize);
            Assert.AreEqual(13000f, health.GetArrayElementAtIndex(0).floatValue);
            Assert.AreEqual(8000f, health.GetArrayElementAtIndex(1).floatValue);
            Assert.GreaterOrEqual(health.GetArrayElementAtIndex(2).floatValue, health.GetArrayElementAtIndex(1).floatValue);
        }

        private GameObject Host()
        {
            var host = new GameObject("Loop Cut");
            _made.Add(host);
            return host;
        }

        private bool Switch<T>(string field) where T : Component
        {
            var data = new SerializedObject(Host().AddComponent<T>());
            var property = data.FindProperty(field);
            Assert.IsNotNull(property, typeof(T).Name + " has no " + field);
            return property.boolValue;
        }

        private static GameInput Rested()
        {
            var input = new GameInput();
            input.Clear();
            return input;
        }

        private static void AssertAtRest(GameInput input, string what)
        {
            Assert.IsFalse(input.Howl, what + " howled");
            Assert.IsFalse(input.ToggleNight, what + " turned the night");
            Assert.IsFalse(input.Attack, what + " struck");
            Assert.IsFalse(input.Dash, what + " dashed");
            Assert.IsFalse(input.Confirm, what + " confirmed");
            Assert.IsFalse(input.Restart, what + " restarted");
            Assert.AreEqual(-1, input.Pick, what + " picked a recruit");
            Assert.IsFalse(input.UsingPad, what + " counted as the pad");
        }
    }
}
