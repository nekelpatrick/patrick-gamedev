using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechDemo.Tests
{
    public class SurvivorPlayTests
    {
        private const string SceneName = "TechDemo";
        private const string RunnerAssembly = "UnityEngine.TestRunner";
        private const string OutlineShader = "TechDemo/CardOutline";
        private const float LoadTimeout = 30f;
        private const float HangGuard = 120f;

        private readonly List<GameObject> _parked = new List<GameObject>();
        private readonly HashSet<GameObject> _before = new HashSet<GameObject>();
        private Scene _previous;
        private Scene _scene;
        private DemoContext _context;
        private float _fixedDeltaTime;

        [UnitySetUp]
        public IEnumerator LoadTheDemo()
        {
            _fixedDeltaTime = Time.fixedDeltaTime;
            _previous = SceneManager.GetActiveScene();
            Park();
            TimeControl.Arbiter.Reset();
            Time.timeScale = 1f;
            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            Assert.IsNotNull(load, "the TechDemo scene is not in the build list");
            while (!load.isDone)
            {
                yield return null;
            }
            _scene = SceneManager.GetSceneByName(SceneName);
            SceneManager.SetActiveScene(_scene);
            var bootstrap = FindBootstrap();
            Assert.IsNotNull(bootstrap, "the scene has no TechDemoBootstrap");
            var deadline = Time.realtimeSinceStartup + LoadTimeout;
            while (bootstrap.Context == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            _context = bootstrap.Context;
            Assert.IsNotNull(_context, "the bootstrap never built its context");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadTheDemo()
        {
            if (_scene.IsValid() && _scene.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(_scene);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }
            if (_previous.IsValid())
            {
                SceneManager.SetActiveScene(_previous);
                var roots = _previous.GetRootGameObjects();
                for (var i = 0; i < roots.Length; i++)
                {
                    if (!_before.Contains(roots[i]))
                    {
                        Object.Destroy(roots[i]);
                    }
                }
            }
            var sweep = Resources.UnloadUnusedAssets();
            while (!sweep.isDone)
            {
                yield return null;
            }
            TimeControl.Arbiter.Reset();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _fixedDeltaTime;
            for (var i = 0; i < _parked.Count; i++)
            {
                if (_parked[i] != null)
                {
                    _parked[i].SetActive(true);
                }
            }
            _parked.Clear();
            _before.Clear();
            _context = null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Survivor_StruckFree_KneelsRisesAndWalksTowardTheCamp()
        {
            var game = _context.Game;
            var warmGuard = Time.realtimeSinceStartup + HangGuard;
            while (!game.Warmed && Time.realtimeSinceStartup < warmGuard)
            {
                yield return null;
            }
            Assert.IsTrue(game.Warmed, "the card prewarm never finished");
            var survivor = game.Survivor;
            Assert.IsNotNull(survivor, "the game made no survivor");
            Assert.AreEqual(SurvivorStage.Held, survivor.Stage, "the villager does not start held");
            Assert.IsNotNull(survivor.Man, "no villager stands in the cocoon");
            Assert.AreEqual(UnitKind.Aldeao, survivor.Man.Kind, "the held man is not the villager card");
            Assert.IsNotNull(survivor.Cocoon, "no cocoon grew around him");
            var center = survivor.CocoonCenter;
            Assert.AreEqual(1, WorldLayout.RegionAt(new Vector3(center.x, 0f, center.y)), "the cocoon is not in the Aldeia");
            var renderers = survivor.Cocoon.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(3, renderers.Length, "the cocoon is not built in its three pieces");
            Assert.IsTrue(BlightMaterials.Living(renderers[0].sharedMaterial), "the cocoon is not drawn by the living blight");
            yield return null;
            Assert.IsTrue(survivor.Man.Bound, "the held man stands loose in the cocoon");
            var assets = CardSystem.Ensure(_context).Assets(UnitKind.Aldeao);
            Assert.IsNotNull(assets.Bound, "the villager has no bound loop, so the held man stands frozen");
            var tints = assets.TintCount;
            var framed = assets.FramedCount;
            var origin = center + Vector2.down * 1.6f;
            var strikes = 0;
            while (survivor.Held && strikes < 30)
            {
                Assert.AreEqual(1, game.StrikeSurvivor(origin, Vector2.up, 2.6f, 140f, 30f), "a strike in reach missed the cocoon");
                strikes++;
                yield return null;
            }
            Assert.IsFalse(survivor.Held, "the strikes never opened the cocoon");
            var rig = _context.CameraRig;
            Assert.IsTrue(rig.Lingering, "the camera did not ease in on the freed man");
            var lingerAt = rig.LingerPoint;
            Assert.Less(Vector2.Distance(new Vector2(lingerAt.x, lingerAt.z), center), 0.5f, "the camera lingers away from the cocoon");
            var ash = survivor.Cocoon.AshTint;
            Assert.Less(ash.r + ash.g + ash.b, 0.4f, "the split cocoon turns pale instead of charcoal");
            Assert.AreEqual(0, game.StrikeSurvivor(origin, Vector2.up, 2.6f, 140f, 30f), "the open cocoon still took a blow");
            var knelt = false;
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (survivor.Stage != SurvivorStage.Walking && simulated < 10f && Time.realtimeSinceStartup < guard)
            {
                knelt |= survivor.Stage == SurvivorStage.Kneeling;
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.IsTrue(knelt, "he never dropped to his knees");
            Assert.AreEqual(SurvivorStage.Walking, survivor.Stage, "he never rose to walk");
            yield return null;
            Assert.IsFalse(survivor.Man.Bound, "the freed man still strains against the growth");
            Assert.AreEqual(tints, assets.TintCount, "his freed tint made a new material mid-play");
            Assert.AreEqual(framed, assets.FramedCount, "his freed tint made a new framed material mid-play");
            Assert.IsFalse(survivor.Cocoon.gameObject.activeSelf, "the cocoon did not fall to ash");
            var camp = new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z);
            var start = Vector2.Distance(survivor.ManPosition, camp);
            simulated = 0f;
            while (simulated < 2.5f && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            var now = Vector2.Distance(survivor.ManPosition, camp);
            Assert.Less(now, start - 2f, "he does not walk back toward the camp");
            var card = survivor.Man.transform.position;
            Assert.Less(Vector2.Distance(new Vector2(card.x, card.z), survivor.ManPosition), 0.01f, "the card does not follow the walking man");
            Assert.IsTrue(survivor.Man.Fearless, "he walks cowering");
            Assert.AreEqual(SurvivorStage.Walking, survivor.Stage, "he stopped before the camp");
        }

        [UnityTest]
        public IEnumerator Survivor_RegionCleansed_ReleasesHim()
        {
            var game = _context.Game;
            var survivor = game.Survivor;
            Assert.IsNotNull(survivor, "the game made no survivor");
            Assert.IsTrue(survivor.Held, "the villager does not start held");
            game.ForceCleanseRegion(survivor.Region);
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (survivor.Held && simulated < 20f && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.IsFalse(survivor.Held, "the region's cleanse left him in the cocoon");
            Assert.IsFalse(survivor.Burned, "the cleanse counted as the commander's fire");
            Assert.IsFalse(_context.CameraRig.Lingering, "the cleanse's wide reveal was swapped for the close linger");
        }

        [UnityTest]
        public IEnumerator Commander_Mark_GlowsUnderHisFeet()
        {
            yield return null;
            yield return null;
            var control = _context.Game.GetComponent<CommanderControl>();
            Assert.IsNotNull(control, "the game has no commander control");
            Assert.IsNotNull(control.Mark, "the commander has no ground mark");
            Assert.IsTrue(control.Mark.Built, "the commander's mark was not built");
            Assert.IsTrue(control.Mark.Shown, "the commander's mark is hidden while he stands");
            var mark = _context.Game.Commander.Find("Commander Mark");
            Assert.IsNotNull(mark, "the mark does not ride under the commander");
            Assert.Less(mark.position.y, 0.1f, "the mark floats above the ground");
        }

        [UnityTest]
        public IEnumerator Abbey_MainWall_BlocksEveryStepAlongItsLength()
        {
            yield return null;
            var arena = _context.Arena;
            Assert.IsNotNull(arena);
            var wallZ = WorldLayout.NorthZ - 1.7f;
            for (var x = -27f; x <= 21f; x += 0.5f)
            {
                Assert.IsTrue(arena.Blocked(new Vector3(x, 0f, wallZ), 0.3f), "a unit can walk into the abbey's main wall at x " + x);
            }
            Assert.IsFalse(arena.Blocked(AbbeyBuilder.PortalPosition, 0.3f), "the wall blocks the ground in front of its portal");
        }

        [UnityTest]
        public IEnumerator Commander_Down_GreysWithoutMakingAMaterialMidPlay()
        {
            yield return null;
            yield return null;
            var assets = CardSystem.Ensure(_context).Assets(UnitKind.Commander);
            var tints = assets.TintCount;
            var framed = assets.FramedCount;
            _context.Game.CommanderDowned(Vector2.right);
            yield return null;
            Assert.IsTrue(_context.Game.GetComponent<CommanderControl>().IsDown, "the commander did not go down");
            Assert.AreEqual(tints, assets.TintCount, "his down tint made a new material mid-play");
            Assert.AreEqual(framed, assets.FramedCount, "his down tint made a new framed material mid-play");
        }

        [UnityTest]
        public IEnumerator Commander_Outline_FollowsTheCardWithoutAPropertyBlock()
        {
            yield return null;
            yield return null;
            var card = ActiveCard(_context.Game.Commander);
            Assert.IsNotNull(card, "the commander has no visible card");
            var outline = Outline(card);
            Assert.IsNotNull(outline, "the commander has no outline");
            Assert.IsTrue(outline.enabled, "the commander's outline is hidden");
            Assert.AreEqual(OutlineShader, outline.sharedMaterial.shader.name, "the outline is not drawn by the outline shader");
            Assert.IsFalse(outline.HasPropertyBlock(), "the outline is driven by a property block");
            var body = outline.transform.parent.GetComponent<MeshFilter>();
            Assert.AreSame(body.sharedMesh, outline.GetComponent<MeshFilter>().sharedMesh, "the outline does not follow the card's frame mesh");
            var cards = Object.FindObjectsByType<CardActor>();
            var soldiers = 0;
            for (var i = 0; i < cards.Length; i++)
            {
                if (cards[i].Kind != UnitKind.Templar || !cards[i].isActiveAndEnabled)
                {
                    continue;
                }
                soldiers++;
                var other = Outline(cards[i]);
                Assert.IsTrue(other == null || !other.enabled, "a templar wears the commander's outline");
                Assert.AreEqual(1f, cards[i].FlashShare, "a templar's hit flash was dimmed with the commander's");
            }
            Assert.Greater(soldiers, 0, "no templar to compare with");
            Assert.That(card.FlashShare, Is.InRange(0.3f, 0.55f), "the commander's hit flash still blows his card out to white");
        }

        private static MeshRenderer Outline(CardActor card)
        {
            var renderers = card.GetComponentsInChildren<MeshRenderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].name == "Card Outline")
                {
                    return renderers[i];
                }
            }
            return null;
        }

        private void Park()
        {
            _parked.Clear();
            _before.Clear();
            for (var s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }
                var roots = scene.GetRootGameObjects();
                for (var i = 0; i < roots.Length; i++)
                {
                    _before.Add(roots[i]);
                    if (roots[i].activeSelf && !RunsTheTests(roots[i]))
                    {
                        roots[i].SetActive(false);
                        _parked.Add(roots[i]);
                    }
                }
            }
        }

        private static bool RunsTheTests(GameObject root)
        {
            var behaviours = root.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i].GetType().Assembly.GetName().Name == RunnerAssembly)
                {
                    return true;
                }
            }
            return false;
        }

        private TechDemoBootstrap FindBootstrap()
        {
            var roots = _scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var bootstrap = roots[i].GetComponent<TechDemoBootstrap>();
                if (bootstrap != null)
                {
                    return bootstrap;
                }
            }
            return null;
        }

        private static CardActor ActiveCard(Transform anchor)
        {
            for (var i = 0; i < anchor.childCount; i++)
            {
                var child = anchor.GetChild(i);
                if (!child.gameObject.activeSelf)
                {
                    continue;
                }
                var card = child.GetComponent<CardActor>();
                if (card != null)
                {
                    return card;
                }
            }
            return null;
        }
    }
}
