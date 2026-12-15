using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TechDemo.Tests
{
    public class ModelActorPlayTests
    {
        private const float WalkSpeed = 1.8f;
        private const float Step = 1f / 60f;

        private readonly List<Object> _made = new List<Object>();
        private bool _ownsSystem;
        private CardActor _actor;
        private float _time;

        [SetUp]
        public void NeedNoOtherCardSystem()
        {
            if (CardSystem.Current != null)
            {
                Assert.Ignore("a card system from a loaded scene is alive");
            }
            ModelLibrary.Enabled = true;
            ModelLibrary.ClearStandIns();
            Time.captureDeltaTime = Step;
        }

        [UnityTearDown]
        public IEnumerator RemoveTheProbe()
        {
            for (var i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null)
                {
                    Object.Destroy(_made[i]);
                }
            }
            _made.Clear();
            if (_ownsSystem && CardSystem.Current != null)
            {
                Object.Destroy(CardSystem.Current.gameObject);
            }
            _ownsSystem = false;
            _actor = null;
            ModelLibrary.ClearStandIns();
            ModelLibrary.Enabled = true;
            Time.captureDeltaTime = 0f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Model_TemplarWalkedAndKilled_RagdollsThenReturnsToThePool()
        {
            RequireModel(UnitKind.Templar);
            yield return MakeActor(UnitKind.Templar, Vector3.zero);
            var body = _actor.Model;
            Assert.IsNotNull(body, "the templar has a model but spawned as a card");
            Assert.IsFalse(_actor.transform.Find("Card").GetComponent<MeshRenderer>().enabled, "the card still shows under the model");
            Assert.IsTrue(AnyShown(body.Rig), "the model is hidden after spawn");
            var models = CardSystem.Current.Models;
            var data = body.Kind;
            Debug.Log("MODELDATA " + data.Kind + " scale " + F(data.Scale) + " height " + F(data.Height) + " walk " + F(data.WalkSpeed) + " run " + F(data.RunSpeed) + " hit " + F(data.HitTime) + " measured " + data.Measured + " human " + data.Human);
            int pooled = models.FreeCorpses(UnitKind.Templar);
            Assert.Greater(pooled, 0, "no corpses were warmed for the templar");
            var foot = body.Rig.Animator.isHuman ? body.Rig.Animator.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            var direction = new Vector3(1f, 0f, 1f).normalized;
            var footTrail = new List<Vector3>();
            for (var i = 0; i < 90; i++)
            {
                _actor.transform.position += direction * (WalkSpeed * Time.deltaTime);
                _actor.SetMotion(direction * WalkSpeed, 4f);
                _actor.Face(direction);
                if (foot != null && i % 10 == 0)
                {
                    footTrail.Add(foot.position - _actor.transform.position);
                }
                yield return null;
            }
            Assert.IsTrue(body.Slot == ModelKind.WalkSlot || body.Slot == ModelKind.RunSlot, "the walking templar plays slot " + body.Slot + ", not his walk or run");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(body.Yaw, ModelMotionMath.Yaw(direction, 0f))), 10f, "the templar does not face where he walks");
            if (foot != null)
            {
                float spread = 0f;
                for (var i = 1; i < footTrail.Count; i++)
                {
                    spread = Mathf.Max(spread, Vector3.Distance(footTrail[i], footTrail[0]));
                }
                Assert.Greater(spread, 0.05f, "the walk clip does not move the feet");
            }
            _actor.PlayAttack(direction, 0.25f);
            yield return null;
            Assert.IsTrue(_actor.Striking, "the strike did not start");
            Assert.AreEqual(ModelKind.AttackSlot, body.Slot);
            _actor.PlayHit(-direction, 0.8f);
            yield return null;
            Assert.Greater(body.Player.OverlayWeight, 0f, "the hit did not flinch the body");
            if (data.Human)
            {
                Assert.IsNotNull(body.Player.OverlayMask, "the flinch overrides the legs mid-stride");
            }
            models.SetCorpseTimes(1.2f, 1.6f, 0.4f);
            _actor.PlayDeath(new Vector3(4f, 3f, 0f), false);
            Assert.IsTrue(body.Dead);
            Assert.IsFalse(AnyShown(body.Rig), "the living model still shows after death");
            Assert.AreEqual(1, models.ActiveCorpses, "no corpse took the body's place");
            var corpse = models.ActiveCorpse(0);
            Assert.IsTrue(corpse.Simulating, "the corpse does not simulate");
            Assert.IsTrue(AnyShown(corpse.Rig), "the corpse is hidden");
            var start = corpse.Center;
            Assert.Less(Vector3.Distance(start, _actor.transform.position + Vector3.up * data.Height * 0.55f), data.Height, "the corpse spawned away from the body");
            if (corpse.Ragdoll != null)
            {
                Assert.IsFalse(corpse.Ragdoll.PelvisBody.isKinematic, "the ragdoll pelvis is still kinematic");
            }
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Vector3.Distance(corpse.Center, start), 0.1f, "the corpse did not move under the blow");
            var waited = 0f;
            while (models.ActiveCorpses > 0 && waited < 8f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(0, models.ActiveCorpses, "the corpse never returned to the pool");
            Assert.AreEqual(pooled, models.FreeCorpses(UnitKind.Templar), "the pool lost a corpse");
            Assert.IsFalse(corpse.Rig.gameObject.activeSelf, "the pooled corpse is still active");
            _actor.ResetForReuse();
            Assert.IsFalse(body.Dead);
            Assert.IsTrue(AnyShown(body.Rig), "the reused templar stays hidden");
        }

        [UnityTest]
        public IEnumerator Model_ActorDisabledAndEnabled_KeepsAnimating()
        {
            RequireModel(UnitKind.Templar);
            yield return MakeActor(UnitKind.Templar, Vector3.zero);
            var body = _actor.Model;
            Assert.IsNotNull(body);
            if (!body.Rig.Animator.isHuman)
            {
                Assert.Ignore("the templar model is not humanoid");
            }
            _actor.gameObject.SetActive(false);
            yield return null;
            _actor.gameObject.SetActive(true);
            _actor.ResetForReuse();
            var hand = body.Rig.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            var direction = Vector3.right;
            var first = Vector3.zero;
            var moved = 0f;
            for (var i = 0; i < 60; i++)
            {
                _actor.transform.position += direction * (WalkSpeed * Time.deltaTime);
                _actor.SetMotion(direction * WalkSpeed, 4f);
                yield return null;
                var local = hand.position - _actor.transform.position;
                if (i == 10)
                {
                    first = local;
                }
                else if (i > 10)
                {
                    moved = Mathf.Max(moved, Vector3.Distance(local, first));
                }
            }
            Assert.Greater(moved, 0.03f, "the model froze after its actor was disabled and enabled");
        }

        [UnityTest]
        public IEnumerator Model_FamintoLiesThenRises_GetsUpFromASettledBody()
        {
            RequireModel(UnitKind.Faminto);
            yield return MakeActor(UnitKind.Faminto, new Vector3(-2f, 0f, 1f));
            var body = _actor.Model;
            Assert.IsNotNull(body, "the faminto has a model but spawned as a card");
            if (!body.Rig.Animator.isHuman)
            {
                Assert.Ignore("the faminto model is not humanoid");
            }
            var models = CardSystem.Current.Models;
            Assert.Greater(body.Kind.LiePoses.Length, 0, "no lying pose was settled for the faminto");
            _actor.Face(Vector3.left);
            _actor.SetLying(true);
            Assert.IsTrue(_actor.IsLying, "the faminto did not lie down");
            Assert.IsTrue(AnyShown(body.Rig), "the lying faminto is hidden");
            Assert.AreEqual(0, models.ActiveCorpses, "lying down took a body from the death pool");
            yield return null;
            yield return null;
            var hips = body.Rig.Hips;
            var head = body.Rig.Head;
            Assert.Less(hips.position.y, 0.45f, "the lying body's hips float " + F(hips.position.y) + " m above the ground");
            Assert.Less(Mathf.Abs(head.position.y - hips.position.y), 0.5f, "the lying body is not lying down");
            var middle = (hips.position + head.position) * 0.5f;
            var foot = _actor.transform.position;
            Assert.Less(new Vector2(middle.x - foot.x, middle.z - foot.z).magnitude, 0.4f, "the lying body lies away from its unit");
            _actor.PlayRise(1.5f);
            Assert.IsTrue(_actor.IsRising, "the faminto did not start to rise");
            var lowest = head.position.y;
            for (var i = 0; i < 120 && _actor.IsRising; i++)
            {
                yield return null;
            }
            Assert.IsFalse(_actor.IsRising, "the faminto never finished rising");
            yield return null;
            Assert.Greater(head.position.y, lowest + 0.8f, "he rose but his head stays at " + F(head.position.y) + " m");
        }

        [UnityTest]
        public IEnumerator Model_CardsSwitchOff_KindStaysACard()
        {
            ModelLibrary.Enabled = false;
            yield return MakeActor(UnitKind.Templar, Vector3.zero);
            Assert.IsNull(_actor.Model, "the switch did not keep the templar a card");
            Assert.IsTrue(_actor.transform.Find("Card").GetComponent<MeshRenderer>().enabled, "the card is hidden");
        }

        [UnityTest]
        public IEnumerator Model_GenericStandIn_DiesAsOneBodyAndReturns()
        {
            var standIn = GenericStandIn();
            ModelLibrary.SetStandIn(UnitKind.CaoDeFerro, standIn, null);
            yield return MakeActor(UnitKind.CaoDeFerro, new Vector3(3f, 0f, 0f));
            var body = _actor.Model;
            Assert.IsNotNull(body, "the stand-in did not replace the card");
            Assert.IsFalse(body.Kind.Human);
            var models = CardSystem.Current.Models;
            models.SetCorpseTimes(1f, 1.2f, 0.3f);
            _actor.PlayDeath(new Vector3(-2f, 2f, 1f), true);
            Assert.AreEqual(1, models.ActiveCorpses);
            var corpse = models.ActiveCorpse(0);
            Assert.IsNull(corpse.Ragdoll, "a generic rig built a humanoid ragdoll");
            var start = corpse.Center;
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(Vector3.Distance(corpse.Center, start), 0.05f, "the single body did not move");
            var waited = 0f;
            while (models.ActiveCorpses > 0 && waited < 6f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(0, models.ActiveCorpses, "the stand-in corpse never returned");
        }

        [UnityTest]
        public IEnumerator Model_TwentyFamintosDieInThreeFrames_NoBodyStandsOrVanishesMidFall()
        {
            RequireModel(UnitKind.Faminto);
            _ownsSystem = true;
            var actors = new List<CardActor>();
            for (var i = 0; i < 20; i++)
            {
                actors.Add(Spawn(UnitKind.Faminto, new Vector3((i % 5) * 0.7f, 0f, (i / 5) * 0.7f)));
            }
            for (var i = 0; i < 5; i++)
            {
                yield return null;
            }
            var first = actors[0].Model;
            Assert.IsNotNull(first, "the faminto has a model but spawned as a card");
            if (!first.Rig.Animator.isHuman)
            {
                Assert.Ignore("the faminto model is not humanoid");
            }
            Assert.Greater(first.Kind.LiePoses.Length, 0, "no lying pose was settled for the faminto");
            var models = CardSystem.Current.Models;
            var killed = 0;
            for (var frame = 0; frame < 3; frame++)
            {
                for (var k = 0; k < 7 && killed < actors.Count; k++)
                {
                    var angle = killed * 47f * Mathf.Deg2Rad;
                    actors[killed].PlayDeath(new Vector3(Mathf.Cos(angle) * 3f, 2.5f, Mathf.Sin(angle) * 3f), false);
                    killed++;
                }
                yield return null;
            }
            int peak = models.ActiveCorpses;
            Assert.Greater(peak, 0, "no corpse took the bodies' place");
            var waited = 0f;
            while (waited < 0.6f)
            {
                Assert.GreaterOrEqual(models.ActiveCorpses, peak, "a fresh corpse vanished mid-fall");
                waited += Time.deltaTime;
                yield return null;
            }
            waited = 0f;
            while (Unsettled(models) && waited < 5f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(Unsettled(models), "corpses are still falling or laying down after 5 s");
            for (var i = 0; i < models.ActiveCorpses; i++)
            {
                var corpse = models.ActiveCorpse(i);
                var rise = corpse.Rig.Head.position.y - corpse.Rig.Hips.position.y;
                Assert.LessOrEqual(rise, 0.5f, "corpse " + i + " stands frozen with its head " + F(rise) + " m above its hips");
            }
        }

        [UnityTest]
        public IEnumerator Model_CommanderAndChaplain_HoldTheirIronInTheRightHand()
        {
            RequireModel(UnitKind.Commander);
            yield return MakeActor(UnitKind.Commander, Vector3.zero);
            var body = _actor.Model;
            Assert.IsNotNull(body, "the commander has a model but spawned as a card");
            if (!body.Rig.Animator.isHuman)
            {
                Assert.Ignore("the commander model is not humanoid");
            }
            var sword = body.Rig.Prop;
            Assert.IsNotNull(sword, "the commander holds no sword");
            var hand = body.Rig.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.AreSame(hand, sword.parent, "the sword is not in his right hand");
            var blade = sword.GetComponent<MeshRenderer>();
            Assert.IsNotNull(blade.sharedMaterial, "the sword has no material");
            Assert.IsTrue(blade.enabled, "the sword is hidden on a living commander");
            Assert.Less(Vector3.Distance(sword.position, hand.position), 0.2f, "the grip sits away from the hand");
            _actor.PlayDeath(new Vector3(2f, 2f, 0f), false);
            Assert.IsFalse(blade.enabled, "the living sword still shows after he dies");
            if (ModelLibrary.LoadModel(UnitKind.Chaplain) == null)
            {
                yield break;
            }
            yield return MakeActor(UnitKind.Chaplain, new Vector3(3f, 0f, 0f));
            var chaplain = _actor.Model;
            Assert.IsNotNull(chaplain, "the chaplain has a model but spawned as a card");
            Assert.IsNotNull(chaplain.Rig.Prop, "the chaplain holds no lantern");
            Assert.AreSame(chaplain.Rig.Prop, _actor.HeldProp, "the lantern light has nothing to follow");
        }

        [UnityTest]
        public IEnumerator Model_TemplarAndCrossbowman_CarryTheirBuiltGear()
        {
            RequireModel(UnitKind.Templar);
            if (ModelLibrary.LoadProp(ModelProp.Spear) == null || ModelLibrary.LoadProp(ModelProp.Shield) == null)
            {
                Assert.Ignore("the props are not imported");
            }
            yield return MakeActor(UnitKind.Templar, Vector3.zero);
            var templar = _actor.Model;
            Assert.IsNotNull(templar, "the templar has a model but spawned as a card");
            if (!templar.Rig.Animator.isHuman)
            {
                Assert.Ignore("the templar model is not humanoid");
            }
            var animator = templar.Rig.Animator;
            var spear = templar.Rig.Prop;
            var shield = templar.Rig.ArmProp;
            Assert.IsNotNull(spear, "the templar holds no spear");
            Assert.IsNotNull(shield, "the templar has no shield");
            Assert.AreSame(animator.GetBoneTransform(HumanBodyBones.RightHand), spear.parent, "the spear is not in his right hand");
            Assert.AreSame(animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), shield.parent, "the shield is not on his left forearm");
            Assert.Less(Vector3.Distance(spear.position, spear.parent.position), 0.2f, "the spear grip sits away from the hand");
            var spearLook = spear.GetComponent<MeshRenderer>();
            var shieldLook = shield.GetComponent<MeshRenderer>();
            Assert.IsTrue(spearLook.enabled && shieldLook.enabled, "the gear is hidden on a living templar");
            Assert.Greater(Vector3.Dot(spear.up, Vector3.up), 0.8f, "the spear does not stand upright at rest");
            _actor.PlayDeath(new Vector3(2f, 2f, 0f), false);
            Assert.IsFalse(spearLook.enabled || shieldLook.enabled, "the gear still shows on the living rig after death");
            if (ModelLibrary.LoadModel(UnitKind.Crossbowman) == null || ModelLibrary.LoadProp(ModelProp.Crossbow) == null)
            {
                yield break;
            }
            yield return MakeActor(UnitKind.Crossbowman, new Vector3(3f, 0f, 0f));
            var crossbowman = _actor.Model;
            Assert.IsNotNull(crossbowman, "the crossbowman has a model but spawned as a card");
            var crossbow = crossbowman.Rig.Prop;
            Assert.IsNotNull(crossbow, "the crossbowman holds no crossbow");
            Assert.AreSame(crossbowman.Rig.Animator.GetBoneTransform(HumanBodyBones.RightHand), crossbow.parent, "the crossbow is not in his right hand");
            Assert.IsNull(crossbowman.Rig.ArmProp, "the crossbowman carries a shield");
            Assert.GreaterOrEqual(crossbowman.Kind.AimTime, 0f, "no aim was found in the shooting clip");
        }

        [UnityTest]
        public IEnumerator Model_FamintoChasing_PlantedFootHoldsTheGround()
        {
            RequireModel(UnitKind.Faminto);
            yield return MakeActor(UnitKind.Faminto, Vector3.zero);
            var body = _actor.Model;
            Assert.IsNotNull(body, "the faminto has a model but spawned as a card");
            if (!body.Rig.Animator.isHuman)
            {
                Assert.Ignore("the faminto model is not humanoid");
            }
            var left = body.Rig.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = body.Rig.Animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var direction = new Vector3(1f, 0f, 0.4f).normalized;
            var speeds = new[] { 1.4f, 1.9f, 2.3f };
            for (var s = 0; s < speeds.Length; s++)
            {
                var speed = speeds[s];
                var lows = new List<float>();
                var slips = new List<float>();
                var lastFoot = Vector3.zero;
                var lastLeft = false;
                for (var i = 0; i < 150; i++)
                {
                    _actor.transform.position += direction * (speed * Time.deltaTime);
                    _actor.SetMotion(direction * speed, 4f);
                    _actor.Face(direction);
                    yield return null;
                    var leftLow = left.position.y <= right.position.y;
                    var foot = leftLow ? left.position : right.position;
                    if (i > 40 && leftLow == lastLeft)
                    {
                        var moved = foot - lastFoot;
                        moved.y = 0f;
                        lows.Add(foot.y);
                        slips.Add(moved.magnitude / Time.deltaTime);
                    }
                    lastFoot = foot;
                    lastLeft = leftLow;
                }
                var floor = float.MaxValue;
                for (var i = 0; i < lows.Count; i++)
                {
                    floor = Mathf.Min(floor, lows[i]);
                }
                float total = 0f;
                var planted = 0;
                for (var i = 0; i < lows.Count; i++)
                {
                    if (lows[i] < floor + 0.04f)
                    {
                        total += slips[i];
                        planted++;
                    }
                }
                Assert.Greater(planted, 5, "no planted frames at " + F(speed) + " m/s");
                var slip = total / planted;
                Debug.Log("FOOTSLIP faminto speed " + F(speed) + " slot " + body.Slot + " planted foot " + F(slip) + " m/s over " + planted + " frames");
                Assert.Less(slip, speed * 0.4f, "the planted foot slides at " + F(slip) + " m/s while the faminto moves at " + F(speed) + " m/s");
            }
        }

        [UnityTest]
        public IEnumerator Model_Ticks_DoNotAllocate()
        {
            RequireModel(UnitKind.Templar);
            yield return MakeActor(UnitKind.Templar, Vector3.zero);
            Assert.IsNotNull(_actor.Model);
            RunTicks();
            Assert.That(RunTicks, Is.Not.AllocatingGCMemory());
        }

        private void RunTicks()
        {
            for (var i = 0; i < 60; i++)
            {
                Tick(Vector3.right * WalkSpeed);
            }
            _actor.PlayAttack(Vector3.left, 0.25f);
            _actor.PlayHit(Vector3.right, 0.6f);
            _actor.SetGlow(new Color(0.8f, 0.3f, 0.1f));
            for (var i = 0; i < 60; i++)
            {
                Tick(Vector3.zero);
            }
            _actor.SetGlow(Color.black);
            _actor.CancelAttack();
            for (var i = 0; i < 20; i++)
            {
                Tick(Vector3.forward * 4f);
            }
        }

        private void Tick(Vector3 velocity)
        {
            _actor.SetMotion(velocity, 4.6f);
            _time += Step;
            _actor.Tick(Step, _time);
        }

        private IEnumerator MakeActor(UnitKind kind, Vector3 position)
        {
            _ownsSystem = true;
            var host = new GameObject("Model Probe");
            _made.Add(host);
            host.transform.position = position;
            _actor = host.AddComponent<CardActor>();
            _actor.Setup(kind, null);
            if (_actor.Model != null)
            {
                _actor.Model.Rig.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            for (var i = 0; i < 5; i++)
            {
                yield return null;
            }
            _time = Time.time;
        }

        private CardActor Spawn(UnitKind kind, Vector3 position)
        {
            var host = new GameObject("Model Probe " + kind);
            _made.Add(host);
            host.transform.position = position;
            var actor = host.AddComponent<CardActor>();
            actor.Setup(kind, null);
            if (actor.Model != null)
            {
                actor.Model.Rig.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            return actor;
        }

        private static bool Unsettled(ModelSystem models)
        {
            for (var i = 0; i < models.ActiveCorpses; i++)
            {
                var state = models.ActiveCorpse(i).State;
                if (state == ModelCorpseState.Falling || state == ModelCorpseState.Laying)
                {
                    return true;
                }
            }
            return false;
        }

        private GameObject GenericStandIn()
        {
            var root = new GameObject("Stand-in Hound");
            root.SetActive(false);
            _made.Add(root);
            root.AddComponent<Animator>();
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            body.transform.localScale = new Vector3(0.5f, 0.6f, 1.2f);
            return root;
        }

        private static void RequireModel(UnitKind kind)
        {
            if (ModelLibrary.LoadModel(kind) == null)
            {
                Assert.Ignore("no " + kind + " model in Resources/" + ModelLibrary.Characters + " yet");
            }
        }

        private static bool AnyShown(ModelRig rig)
        {
            var renderers = rig.Renderers;
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].enabled && renderers[i].gameObject.activeInHierarchy)
                {
                    return true;
                }
            }
            return false;
        }

        private static string F(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
