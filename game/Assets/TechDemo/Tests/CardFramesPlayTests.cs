using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core.Animation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TechDemo.Tests
{
    public class CardFramesPlayTests
    {
        private const float WalkSpeed = 3f;
        private const float MaxSpeed = 4.6f;
        private const float Impact = 0.22f;
        private const float Step = 1f / 60f;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        private readonly List<GameObject> _made = new List<GameObject>();
        private bool _ownsSystem;
        private CardActor _actor;
        private CardKindAssets _assets;
        private Transform _cardTransform;
        private MeshRenderer _card;
        private MeshFilter _cardFilter;
        private MeshRenderer _shadow;
        private MeshFilter _shadowFilter;
        private float _time;

        [SetUp]
        public void NeedNoOtherCardSystem()
        {
            if (CardSystem.Current != null)
            {
                Assert.Ignore("a card system from a loaded scene is alive, its camera could cull the probe");
            }
            ModelLibrary.Enabled = false;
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
            _assets = null;
            ModelLibrary.Enabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Walk_MovingCard_ShowsAdvancingCellsOnCardAndShadow()
        {
            var walk = RequireClip(UnitKind.Templar, CardClipLibrary.WalkName);
            yield return MakeProbe(UnitKind.Templar);
            Assert.IsNotNull(_assets.Framed(walk), "the templar has walk frames but no framed mesh");
            var cells = new HashSet<int>();
            for (var i = 0; i < 90; i++)
            {
                Tick(CardView.Right * WalkSpeed);
                if (i < 18)
                {
                    continue;
                }
                Assert.IsTrue(Shows(_card, walk.Atlas), "the card does not show the walk atlas");
                Assert.IsTrue(Shows(_shadow, walk.Atlas), "the shadow does not cut its silhouette from the walk atlas");
                var cell = _assets.CellIndex(walk, _cardFilter.sharedMesh);
                Assert.GreaterOrEqual(cell, 0, "the card is not on a walk cell");
                Assert.AreSame(_cardFilter.sharedMesh, _shadowFilter.sharedMesh, "the shadow shows another cell than the card");
                cells.Add(cell);
            }
            Assert.GreaterOrEqual(cells.Count, 3, "the walk cells do not advance");
        }

        [UnityTest]
        public IEnumerator Walk_CardStops_ShowsIdleFramesOrTheStillArt()
        {
            var walk = RequireClip(UnitKind.Templar, CardClipLibrary.WalkName);
            var idle = CardClipLibrary.Load(UnitKind.Templar, CardClipLibrary.IdleName);
            yield return MakeProbe(UnitKind.Templar);
            Drive(CardView.Right * WalkSpeed, 36);
            Assert.IsTrue(Shows(_card, walk.Atlas), "the card never started walking");
            Drive(Vector3.zero, 30);
            if (idle != null)
            {
                Assert.IsTrue(Shows(_card, idle.Atlas), "the still card does not show its idle atlas");
                Assert.IsTrue(Shows(_shadow, idle.Atlas), "the still shadow does not follow the idle atlas");
                Assert.GreaterOrEqual(_assets.CellIndex(idle, _cardFilter.sharedMesh), 0, "the still card is not on an idle cell");
                yield break;
            }
            Assert.IsTrue(Shows(_card, _assets.Texture), "the still card did not go back to its own art");
            Assert.AreSame(_assets.CardMesh, _cardFilter.sharedMesh, "the still card is not back on its own mesh");
            Assert.AreSame(_assets.CardMesh, _shadowFilter.sharedMesh, "the still shadow is not back on the card mesh");
        }

        [UnityTest]
        public IEnumerator Bound_HeldVillager_PlaysTheBoundLoopAndStrainsThenGoesBackToIdle()
        {
            var bound = RequireClip(UnitKind.Aldeao, CardClipLibrary.BoundName);
            var idle = RequireClip(UnitKind.Aldeao, CardClipLibrary.IdleName);
            yield return MakeProbe(UnitKind.Aldeao);
            Assert.AreSame(bound, _assets.Bound, "the villager's bound loop was turned off at load");
            Drive(Vector3.zero, 12);
            Assert.IsTrue(Shows(_card, idle.Atlas), "the loose villager does not stand in his idle clip");
            _actor.SetBound(1f);
            Tick(Vector3.zero);
            Assert.IsTrue(_actor.Bound);
            var cells = new HashSet<int>();
            var low = float.MaxValue;
            var high = float.MinValue;
            for (var i = 0; i < 150; i++)
            {
                Tick(Vector3.zero);
                Assert.IsTrue(Shows(_card, bound.Atlas), "the held man does not show his bound loop");
                Assert.IsTrue(Shows(_shadow, bound.Atlas), "the held man's shadow does not follow the bound loop");
                Assert.IsFalse(_card.HasPropertyBlock(), "the bound loop carries a property block and leaves the SRP Batcher");
                var cell = _assets.CellIndex(bound, _cardFilter.sharedMesh);
                Assert.GreaterOrEqual(cell, 0, "the held man is not on a bound cell");
                Assert.AreSame(_cardFilter.sharedMesh, _shadowFilter.sharedMesh, "the shadow shows another bound cell than the card");
                cells.Add(cell);
                var x = _cardTransform.localPosition.x;
                low = Mathf.Min(low, x);
                high = Mathf.Max(high, x);
            }
            Assert.GreaterOrEqual(cells.Count, 6, "the bound loop does not advance");
            Assert.Greater(high - low, 0.002f, "the bound man does not strain against the growth");
            _actor.SetBound(0f);
            Assert.IsFalse(_actor.Bound);
            Tick(Vector3.zero);
            Assert.IsTrue(Shows(_card, idle.Atlas), "the freed man stays in his bound loop");
            Assert.GreaterOrEqual(_assets.CellIndex(idle, _cardFilter.sharedMesh), 0, "the freed man is not on an idle cell");
        }

        [UnityTest]
        public IEnumerator Bound_KindWithoutBoundLoop_FreezesItsIdleCellThenMovesFree()
        {
            RequireClip(UnitKind.Templar, CardClipLibrary.IdleName);
            if (CardClipLibrary.Load(UnitKind.Templar, CardClipLibrary.BoundName) != null)
            {
                Assert.Ignore("the templar has a bound loop now, so this fallback is not reached");
            }
            yield return MakeProbe(UnitKind.Templar);
            Assert.IsNull(_assets.Bound);
            Drive(Vector3.zero, 12);
            _actor.SetBound(1f);
            Tick(Vector3.zero);
            var held = _cardFilter.sharedMesh;
            for (var i = 0; i < 90; i++)
            {
                Tick(Vector3.zero);
                Assert.AreSame(held, _cardFilter.sharedMesh, "a bound card with no bound loop keeps breathing through its idle clip");
            }
            _actor.SetBound(0f);
            var moved = false;
            for (var i = 0; i < 90 && !moved; i++)
            {
                Tick(Vector3.zero);
                moved = !ReferenceEquals(held, _cardFilter.sharedMesh);
            }
            Assert.IsTrue(moved, "the freed card stays frozen on one cell");
        }

        [UnityTest]
        public IEnumerator Walk_MovingScreenLeft_MirrorsTheFrames()
        {
            var walk = RequireClip(UnitKind.Templar, CardClipLibrary.WalkName);
            yield return MakeProbe(UnitKind.Templar);
            Drive(-CardView.Right * WalkSpeed, 36);
            Assert.IsTrue(Shows(_card, walk.Atlas), "the card does not walk screen-left");
            Assert.Less(_cardTransform.localScale.x, 0f, "the frames are not mirrored when walking screen-left");
            Drive(CardView.Right * WalkSpeed, 36);
            Assert.Greater(_cardTransform.localScale.x, 0f, "the frames stay mirrored when walking screen-right");
        }

        [UnityTest]
        public IEnumerator Attack_Strike_PeakCellLandsOnTheImpactThenReturns()
        {
            var attack = RequireClip(UnitKind.Crossbowman, CardClipLibrary.AttackName);
            yield return MakeProbe(UnitKind.Crossbowman);
            _actor.PlayAttack(CardView.Right, Impact);
            var clock = 0f;
            var last = -1;
            var reachedPeak = false;
            var ended = false;
            for (var i = 0; i < 180; i++)
            {
                Tick(Vector3.zero);
                if (i > 0)
                {
                    clock += Step;
                }
                if (!Shows(_card, attack.Atlas))
                {
                    Assert.Greater(clock, Impact, "the strike left its atlas before the impact");
                    ended = true;
                    break;
                }
                Assert.IsTrue(Shows(_shadow, attack.Atlas), "the shadow does not follow the strike");
                var cell = _assets.CellIndex(attack, _cardFilter.sharedMesh);
                Assert.GreaterOrEqual(cell, 0, "the card is not on an attack cell");
                Assert.GreaterOrEqual(cell, last, "the strike played a cell backwards");
                if (clock < Impact)
                {
                    Assert.Less(cell, attack.PeakFrame, "the peak cell shows before the impact");
                }
                else if (!reachedPeak)
                {
                    Assert.AreEqual(attack.PeakFrame, cell, "the peak cell did not land on the frame the gameplay clock reached the impact");
                    reachedPeak = true;
                }
                last = cell;
            }
            Assert.IsTrue(reachedPeak, "the strike never reached its peak cell");
            Assert.IsTrue(ended, "the strike never handed the card back");
        }

        [UnityTest]
        public IEnumerator Attack_LandedEarly_ShowsThePeakCellThatFrame()
        {
            var attack = RequireClip(UnitKind.Crossbowman, CardClipLibrary.AttackName);
            yield return MakeProbe(UnitKind.Crossbowman);
            _actor.PlayAttack(CardView.Right, 0.5f);
            Tick(Vector3.zero);
            Tick(Vector3.zero);
            Assert.Less(_assets.CellIndex(attack, _cardFilter.sharedMesh), attack.PeakFrame, "the windup already shows the peak cell");
            _actor.LandStrike();
            Tick(Vector3.zero);
            Assert.AreEqual(attack.PeakFrame, _assets.CellIndex(attack, _cardFilter.sharedMesh), "a strike that landed early did not jump to its peak cell");
        }

        [UnityTest]
        public IEnumerator Attack_Cancelled_LeavesTheStrikeAtlas()
        {
            var attack = RequireClip(UnitKind.Crossbowman, CardClipLibrary.AttackName);
            yield return MakeProbe(UnitKind.Crossbowman);
            _actor.PlayAttack(CardView.Right, Impact);
            Tick(Vector3.zero);
            Assert.IsTrue(_actor.Striking, "the strike did not start");
            Assert.IsTrue(Shows(_card, attack.Atlas), "the strike does not show its atlas");
            _actor.CancelAttack();
            Tick(Vector3.zero);
            Assert.IsFalse(_actor.Striking, "a cancelled strike still runs");
            Assert.IsFalse(Shows(_card, attack.Atlas), "a cancelled strike kept its atlas");
        }

        [UnityTest]
        public IEnumerator Framed_WalkAndStrike_KeepCardAndShadowOffPropertyBlocks()
        {
            var walk = RequireClip(UnitKind.Crossbowman, CardClipLibrary.WalkName);
            RequireClip(UnitKind.Crossbowman, CardClipLibrary.AttackName);
            yield return MakeProbe(UnitKind.Crossbowman);
            var framed = 0;
            for (var i = 0; i < 60; i++)
            {
                Tick(CardView.Right * WalkSpeed);
                framed += Shows(_card, walk.Atlas) ? 1 : 0;
                Assert.IsFalse(_card.HasPropertyBlock(), "a walking card carries a property block and leaves the SRP Batcher");
                Assert.IsFalse(_shadow.HasPropertyBlock(), "a walking shadow carries a property block and leaves the SRP Batcher");
            }
            _actor.PlayAttack(CardView.Right, Impact);
            for (var i = 0; i < 60; i++)
            {
                Tick(Vector3.zero);
                Assert.IsFalse(_card.HasPropertyBlock(), "a striking card carries a property block and leaves the SRP Batcher");
                Assert.IsFalse(_shadow.HasPropertyBlock(), "a striking shadow carries a property block and leaves the SRP Batcher");
            }
            Assert.Greater(framed, 0, "the probe never played its walk frames");
        }

        [UnityTest]
        public IEnumerator Tick_FramedWalkStrikeAndTurn_AllocatesNothing()
        {
            RequireClip(UnitKind.Crossbowman, CardClipLibrary.WalkName);
            RequireClip(UnitKind.Crossbowman, CardClipLibrary.AttackName);
            yield return MakeProbe(UnitKind.Crossbowman);
            RunTicks();
            Assert.That(RunTicks, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Attack_PaddedClip_KeepsTheCardScaleAndRoomAboveIt()
        {
            var attack = RequireClip(UnitKind.Commander, CardClipLibrary.AttackName);
            Assert.Less(attack.CardRect.z, 0.99f, "the commander attack is no longer padded, so this test checks nothing");
            yield return MakeProbe(UnitKind.Commander);
            Assert.AreSame(attack, _assets.Attack, "the padded commander attack was turned off");
            var mesh = _assets.Framed(attack);
            Assert.AreNotSame(_assets.CardMesh, mesh, "the padded attack has no room for the blade outside the card");
            Assert.GreaterOrEqual(mesh.bounds.max.y, _assets.Height - 0.001f, "the attack mesh is shorter than the card");
            var cell = AtlasFrames.CellScaleOffset(0, attack.Cols, attack.Rows, attack.Atlas.width, attack.Atlas.height, AtlasFrames.HalfTexel);
            Assert.AreEqual(cell.x * attack.CardRect.z, attack.Cell(0).x, 0.00001f, "the attack cells are not scaled to the card inside them");
            _actor.PlayAttack(CardView.Right, Impact);
            for (var i = 0; i < 30 && !Shows(_card, attack.Atlas); i++)
            {
                Tick(Vector3.zero);
            }
            Assert.IsTrue(Shows(_card, attack.Atlas), "the strike never showed the attack atlas");
            Assert.GreaterOrEqual(_assets.CellIndex(attack, _cardFilter.sharedMesh), 0, "the card is not on an attack cell");
            Assert.AreSame(_cardFilter.sharedMesh, _shadowFilter.sharedMesh, "the shadow is not on the card's attack cell");
            Assert.AreEqual(mesh.bounds.max.y, _cardFilter.sharedMesh.bounds.max.y, 0.0001f, "the attack cell lost the room above the card");
        }

        private void RunTicks()
        {
            for (var i = 0; i < 90; i++)
            {
                Tick(CardView.Right * WalkSpeed);
            }
            _actor.PlayAttack(CardView.Right, Impact);
            for (var i = 0; i < 60; i++)
            {
                Tick(Vector3.zero);
            }
            for (var i = 0; i < 30; i++)
            {
                Tick(-CardView.Right * WalkSpeed);
            }
        }

        private void Tick(Vector3 velocity)
        {
            _actor.SetMotion(velocity, MaxSpeed);
            _time += Step;
            _actor.Tick(Step, _time);
        }

        private void Drive(Vector3 velocity, int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                Tick(velocity);
            }
        }

        private static CardClip RequireClip(UnitKind kind, string clipName)
        {
            var clip = CardClipLibrary.Load(kind, clipName);
            if (clip == null)
            {
                Assert.Fail("no " + kind + " " + clipName + " atlas in Resources/" + DemoPaths.Anim + ", the demo would ship that card still");
            }
            return clip;
        }

        private IEnumerator MakeProbe(UnitKind kind)
        {
            _ownsSystem = true;
            var camera = Camera.main;
            var host = new GameObject("Frame Probe");
            _made.Add(host);
            host.transform.position = camera != null ? camera.transform.position + camera.transform.forward * 8f : Vector3.zero;
            _actor = host.AddComponent<CardActor>();
            _actor.Setup(kind, null);
            _cardTransform = host.transform.Find("Card");
            _card = _cardTransform.GetComponent<MeshRenderer>();
            _cardFilter = _cardTransform.GetComponent<MeshFilter>();
            var shadow = host.transform.Find("Card Shadow");
            _shadow = shadow.GetComponent<MeshRenderer>();
            _shadowFilter = shadow.GetComponent<MeshFilter>();
            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }
            _assets = CardSystem.Current.Assets(kind);
            _time = Time.time;
        }

        private static bool Shows(Renderer target, Texture atlas)
        {
            var material = target.sharedMaterial;
            return material != null && atlas != null && material.GetTexture(BaseMapId) == atlas;
        }
    }
}
