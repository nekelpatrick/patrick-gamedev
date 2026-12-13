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
        private const float RobedClearSeconds = 1f;
        private const float RingClearSeconds = 2f;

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
            Assert.AreEqual(UnitKind.Sobrevivente, survivor.Man.Kind, "the held man is not his own survivor card");
            Assert.IsNotNull(survivor.Cocoon, "no cocoon grew around him");
            var center = survivor.CocoonCenter;
            Assert.AreEqual(1, WorldLayout.RegionAt(new Vector3(center.x, 0f, center.y)), "the cocoon is not in the Aldeia");
            var renderers = survivor.Cocoon.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(3, renderers.Length, "the cocoon is not built in its three pieces");
            Assert.IsTrue(BlightMaterials.Living(renderers[0].sharedMaterial), "the cocoon is not drawn by the living blight");
            yield return null;
            Assert.IsTrue(survivor.Man.Bound, "the held man stands loose in the cocoon");
            var assets = CardSystem.Ensure(_context).Assets(UnitKind.Sobrevivente);
            Assert.IsNotNull(assets.Bound, "the survivor has no bound loop, so the held man stands frozen");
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
        public IEnumerator Survivor_Released_NobodyStandsBetweenTheCameraAndHimWhileHeKneels()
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
            var army = game.GetComponent<ArmyBrain>();
            Assert.IsNotNull(army, "the game has no army brain");
            var control = game.GetComponent<CommanderControl>();
            Assert.IsNotNull(control, "the game has no commander control");
            var hud = game.GetComponent<GameHud>();
            Assert.IsNotNull(hud, "the game has no hud");
            var assets = CardSystem.Ensure(_context).Assets(UnitKind.Sobrevivente);
            Assert.IsNotNull(assets.Release, "the survivor has no release clip, so he takes his hoe back in one frame");
            Assert.IsNotNull(survivor.Rim, "no cold light marks the held man");
            var camera = _context.CameraRig.Camera;
            var view = camera.transform.forward;
            var toCamera = new Vector2(-view.x, -view.z).normalized;
            var across = new Vector2(toCamera.y, -toCamera.x);
            var center = survivor.CocoonCenter;
            var hero = control.Unit;
            hero.Invulnerable = true;
            hero.Knock = Vector2.zero;
            hero.Position = center + toCamera * 1.6f + across * 0.15f;
            army.Recruit(UnitKind.Templar, center + toCamera * 1.4f - across * 0.6f, false);
            army.Recruit(UnitKind.Templar, center + toCamera * 2.2f + across * 0.4f, false);
            army.Recruit(UnitKind.Crossbowman, center + toCamera * 1.8f - across * 0.5f, false);
            army.Recruit(UnitKind.Templar, center + toCamera * 2.6f - across * 0.1f, false);
            army.Recruit(UnitKind.Chaplain, center + across * 1.5f, false);
            yield return null;
            yield return null;
            Assert.AreSame(game.Commander, _context.CameraRig.Target, "the camera does not follow the commander, as it does in the game");
            Assert.Greater(Blockers(camera, survivor, UnitKind.Commander), 0, "the test did not put the commander in front of him, so it proves nothing");
            Assert.Greater(Blockers(camera, survivor), 1, "the test placed no ally in front of him, so it proves nothing");
            var origin = center + Vector2.down * 1.6f;
            var strikes = 0;
            while (survivor.Held && strikes < 30)
            {
                game.StrikeSurvivor(origin, Vector2.up, 2.6f, 140f, 30f);
                strikes++;
                yield return null;
            }
            Assert.IsFalse(survivor.Held, "the strikes never opened the cocoon");
            Assert.IsTrue(survivor.Lingered, "a blow freed him but the game did not linger on him");
            var kneelFrames = 0;
            var blockedFrames = 0;
            var heroFrames = 0;
            var lowest = 0f;
            var plainFrames = 0;
            var lastCell = -1;
            var closest = float.MaxValue;
            var worstCenter = 0f;
            var centeredFrames = 0;
            var risingFrames = 0;
            var bannerGone = 0;
            var chaplainNearest = float.MaxValue;
            var armedNearest = float.MaxValue;
            var armedAt = 0f;
            var start = Vector3.Distance(camera.transform.position, _context.CameraRig.FocusPoint);
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (survivor.Stage != SurvivorStage.Walking && simulated < 12f && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
                var stage = survivor.Stage;
                if (stage != SurvivorStage.Splitting && stage != SurvivorStage.Kneeling && stage != SurvivorStage.Rising)
                {
                    continue;
                }
                var man = survivor.Man;
                lowest = Mathf.Min(lowest, man.PoseOffset.y);
                if (man.ShowsRelease)
                {
                    lastCell = man.ShownCell;
                }
                else
                {
                    plainFrames++;
                }
                if (stage == SurvivorStage.Kneeling)
                {
                    kneelFrames++;
                    if (Blockers(camera, survivor) > 0)
                    {
                        blockedFrames++;
                    }
                    if (Blockers(camera, survivor, UnitKind.Commander) > 0)
                    {
                        heroFrames++;
                    }
                    closest = Mathf.Min(closest, Vector3.Distance(camera.transform.position, _context.CameraRig.FocusPoint));
                    if (_context.CameraRig.LingerWeight > 0.95f)
                    {
                        centeredFrames++;
                        var seen = camera.WorldToViewportPoint(man.transform.position + Vector3.up * 0.8f);
                        worstCenter = Mathf.Max(worstCenter, Mathf.Abs(seen.x - 0.5f));
                    }
                }
                if (stage == SurvivorStage.Rising)
                {
                    risingFrames++;
                    if (hud.ShownBanner != GameText.SurvivorFreed)
                    {
                        bannerGone++;
                    }
                }
                if (simulated >= RobedClearSeconds)
                {
                    chaplainNearest = Mathf.Min(chaplainNearest, NearestKind(UnitKind.Chaplain, man.transform.position));
                }
                if (simulated >= RingClearSeconds)
                {
                    var armed = Mathf.Min(NearestKind(UnitKind.Templar, man.transform.position), NearestKind(UnitKind.Crossbowman, man.transform.position));
                    if (armed < armedNearest)
                    {
                        armedNearest = armed;
                        armedAt = simulated;
                    }
                }
            }
            Assert.AreEqual(SurvivorStage.Walking, survivor.Stage, "he never rose to walk");
            Assert.Greater(kneelFrames, 0, "he never knelt");
            Assert.AreEqual(0, heroFrames, "the commander stood between the camera and him in " + heroFrames + " of " + kneelFrames + " kneeling frames");
            Assert.AreEqual(0, blockedFrames, "someone stood between the camera and him in " + blockedFrames + " of " + kneelFrames + " kneeling frames");
            Assert.GreaterOrEqual(lowest, -0.02f, "his card sank " + (-lowest) + " m into the ground");
            Assert.AreEqual(0, plainFrames, "he dropped out of his release clip mid-release");
            Assert.GreaterOrEqual(lastCell, assets.Release.Frames - 3, "he left the release at cell " + lastCell + ", before it put the hoe in his hands");
            Assert.Less(closest, start - 3f, "the camera did not ease in for the kneel");
            Assert.Greater(centeredFrames, 0, "the linger never reached full weight while he knelt");
            Assert.Less(worstCenter, 0.12f, "the camera kept him " + worstCenter + " of the screen off center while it lingered");
            Assert.Greater(risingFrames, 0, "he never rose");
            Assert.AreEqual(0, bannerGone, "his banner left the screen in " + bannerGone + " of " + risingFrames + " frames of his rise");
            Assert.Less(chaplainNearest, float.MaxValue, "no chaplain was measured while he knelt and rose");
            Assert.GreaterOrEqual(chaplainNearest, 5f, "the robed chaplain came within " + chaplainNearest + " m of the man on his hands and knees");
            Debug.Log("SurvivorPlayTests: nearest armed man " + armedNearest + " m at " + armedAt + " s, nearest chaplain " + chaplainNearest + " m");
            Assert.Less(armedNearest, float.MaxValue, "no armed man of the order was measured while he knelt and rose");
            Assert.GreaterOrEqual(armedNearest, 3f, "an armed man of the order closed to " + armedNearest + " m around the man on his hands and knees, " + armedAt + " s after the blow");
        }

        [UnityTest]
        public IEnumerator Survivor_RegionCleansed_ReleasesHim()
        {
            var game = _context.Game;
            var survivor = game.Survivor;
            Assert.IsNotNull(survivor, "the game made no survivor");
            Assert.IsTrue(survivor.Held, "the villager does not start held");
            var before = game.AliveAllies;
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
            while (game.AliveAllies <= before && simulated < 24f && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.Greater(game.AliveAllies, before, "no villager joined the army after the cleanse");
            Assert.AreEqual(0, KindCount(UnitKind.Sobrevivente, survivor.Man), "a recruit wears the freed survivor's card");
            Assert.Greater(KindCount(UnitKind.Aldeao, null) + KindCount(UnitKind.Aldea, null), 0, "the cleanse recruits lost the villager cards");
        }

        private static int KindCount(UnitKind kind, CardActor except)
        {
            var cards = Object.FindObjectsByType<CardActor>();
            var count = 0;
            for (var i = 0; i < cards.Length; i++)
            {
                if (cards[i] != except && cards[i].Kind == kind && cards[i].isActiveAndEnabled && !cards[i].IsDead)
                {
                    count++;
                }
            }
            return count;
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
        public IEnumerator Commander_BecomesWolfAndMan_KeepsTheHeroFlashShare()
        {
            yield return null;
            yield return null;
            var control = _context.Game.GetComponent<CommanderControl>();
            Assert.IsNotNull(control, "the game has no commander control");
            var share = control.Unit.Card.FlashShare;
            Assert.Less(share, 1f, "the hero's card flashes full white from the start");
            control.BecomeWolf(false);
            Assert.IsTrue(control.IsWolf, "the commander did not become the wolf");
            Assert.AreEqual(share, control.Unit.Card.FlashShare, 1e-4f, "the wolf's card lost the hero's flash share");
            control.BecomeMan(false);
            Assert.IsFalse(control.IsWolf, "the commander did not become a man again");
            Assert.AreEqual(share, control.Unit.Card.FlashShare, 1e-4f, "the man's card lost the hero's flash share after the change back");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Commander_RisesFromDown_ShedsTheStunHeCarried()
        {
            yield return null;
            yield return null;
            var control = _context.Game.GetComponent<CommanderControl>();
            Assert.IsNotNull(control, "the game has no commander control");
            _context.Game.CommanderDowned(Vector2.right);
            yield return null;
            Assert.IsTrue(control.IsDown, "the commander did not go down");
            control.Unit.StunTimer = 30f;
            var deadline = Time.realtimeSinceStartup + 20f;
            while (control.IsDown && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(control.IsDown, "the commander never rose");
            Assert.Less(control.Unit.StunTimer, 1f, "he rose still carrying the stun from before his fall");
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

        private static int Blockers(Camera camera, CocoonSurvivor survivor)
        {
            return Blockers(camera, survivor, null);
        }

        private static int Blockers(Camera camera, CocoonSurvivor survivor, UnitKind? only)
        {
            var man = survivor.Man;
            var manFoot = man.transform.position;
            var manDepth = camera.WorldToScreenPoint(manFoot).z;
            var manRect = ScreenRect(camera, manFoot, man.Height);
            var cards = Object.FindObjectsByType<CardActor>();
            var count = 0;
            for (var i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == man || !card.isActiveAndEnabled || card.IsDead || !Blocks(card.Kind))
                {
                    continue;
                }
                if (only.HasValue && Hero(only.Value) != Hero(card.Kind))
                {
                    continue;
                }
                var foot = card.transform.position;
                if ((foot - manFoot).sqrMagnitude > 64f || camera.WorldToScreenPoint(foot).z >= manDepth)
                {
                    continue;
                }
                if (ScreenRect(camera, foot, card.Height).Overlaps(manRect))
                {
                    count++;
                }
            }
            return count;
        }

        private static bool Blocks(UnitKind kind)
        {
            return Hero(kind) || kind == UnitKind.Templar || kind == UnitKind.Crossbowman || kind == UnitKind.Chaplain || kind == UnitKind.Aldeao || kind == UnitKind.Aldea;
        }

        private static bool Hero(UnitKind kind)
        {
            return kind == UnitKind.Commander || kind == UnitKind.Wolf;
        }

        private static float NearestKind(UnitKind kind, Vector3 position)
        {
            var cards = Object.FindObjectsByType<CardActor>();
            var nearest = float.MaxValue;
            for (var i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card.Kind != kind || !card.isActiveAndEnabled || card.IsDead)
                {
                    continue;
                }
                var offset = card.transform.position - position;
                offset.y = 0f;
                nearest = Mathf.Min(nearest, offset.magnitude);
            }
            return nearest;
        }

        private static Rect ScreenRect(Camera camera, Vector3 foot, float height)
        {
            var right = camera.transform.right;
            right.y = 0f;
            var half = right.normalized * (height * 0.22f);
            var low = camera.WorldToScreenPoint(foot - half);
            var high = camera.WorldToScreenPoint(foot + half + Vector3.up * height);
            return Rect.MinMaxRect(Mathf.Min(low.x, high.x), Mathf.Min(low.y, high.y), Mathf.Max(low.x, high.x), Mathf.Max(low.y, high.y));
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
