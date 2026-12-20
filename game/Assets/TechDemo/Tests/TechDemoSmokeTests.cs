using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TechDemo.Tests
{
    public class TechDemoSmokeTests
    {
        private const string SceneName = "TechDemo";
        private const string RunnerAssembly = "UnityEngine.TestRunner";
        private const float LoadTimeout = 30f;
        private const float CleanseSimSeconds = 20f;
        private const float HangGuard = 120f;

        private readonly List<GameObject> _parked = new List<GameObject>();
        private readonly HashSet<GameObject> _before = new HashSet<GameObject>();
        private readonly List<GameObject> _pinned = new List<GameObject>();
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
                if (SceneManager.loadedSceneCount < 2)
                {
                    SceneManager.SetActiveScene(SceneManager.CreateScene("Test Hold"));
                }
                var unload = SceneManager.UnloadSceneAsync(_scene);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }
            var home = _previous.IsValid() && _previous.isLoaded ? _previous : SceneManager.GetActiveScene();
            for (var i = 0; i < _pinned.Count; i++)
            {
                if (_pinned[i] != null && _pinned[i].scene != home)
                {
                    SceneManager.MoveGameObjectToScene(_pinned[i], home);
                }
            }
            _pinned.Clear();
            if (_previous.IsValid() && _previous.isLoaded)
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
        public IEnumerator Bootstrap_OnLoad_BuildsEveryModule()
        {
            Assert.IsNotNull(_context.CameraRig, "no camera rig");
            Assert.IsNotNull(_context.CameraRig.Camera, "the camera rig made no camera");
            Assert.IsNotNull(_context.Lighting, "no lighting");
            Assert.IsNotNull(_context.Rust, "no rust field");
            Assert.IsNotNull(_context.Arena, "no arena");
            Assert.IsNotNull(_context.Vfx, "no vfx library");
            Assert.IsNotNull(_context.Audio, "no audio");
            Assert.IsNotNull(_context.HitStop, "no hit stop");
            Assert.IsNotNull(_context.Game, "no game");
            Assert.AreEqual(WorldLayout.RegionCount, _context.Arena.MouthCount, "one mouth per region");
            for (var i = 0; i < WorldLayout.RegionCount; i++)
            {
                Assert.AreEqual(WorldLayout.MouthPosition(i), _context.Arena.MouthPosition(i), "mouth " + i + " is off the shared layout");
            }
            Assert.IsNotNull(_context.Rust.MapTexture, "the rust field made no map");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CleanseWave_Particles_StaySmallOnScreen()
        {
            Transform wave = null;
            foreach (var child in _context.Vfx.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Cleanse Wave")
                {
                    wave = child;
                    break;
                }
            }
            Assert.IsNotNull(wave, "no cleanse wave under the vfx library");
            var capped = 0;
            foreach (var renderer in wave.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (renderer.name == "Fire" || renderer.name == "Embers" || renderer.name == "Flakes")
                {
                    Assert.LessOrEqual(renderer.maxParticleSize, 0.04f + 1e-4f, renderer.name + " can still fill the lens");
                    capped++;
                }
            }
            Assert.AreEqual(3, capped, "fire, embers and flakes are all capped");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LevelUp_Effect_StaysLowAndShortAtTheFeet()
        {
            Transform root = null;
            for (var frame = 0; frame < 120 && root == null; frame++)
            {
                foreach (var child in _context.Vfx.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "LevelUp")
                    {
                        root = child;
                        break;
                    }
                }
                if (root == null)
                {
                    yield return null;
                }
            }
            Assert.IsNotNull(root, "no level up effect under the vfx library after 120 frames");
            var layers = 0;
            foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                Assert.LessOrEqual(main.startLifetime.constantMax, 0.45f, system.name + " lingers and hides the commander");
                var shape = system.shape;
                Assert.LessOrEqual(shape.position.y, 0.35f, system.name + " glows above the feet");
                layers++;
            }
            Assert.Greater(layers, 0, "the level up effect has no particles");
            Assert.LessOrEqual(_context.Vfx.LevelUpColumnHeight, 0.8f, "the level up light is a column that swallows the commander");
            Assert.LessOrEqual(_context.Vfx.LevelUpColumnSeconds, 0.5f, "the level up column holds too long");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Start_OnLoad_LandIsTakenAroundTheCamp()
        {
            Assert.Less(_context.Rust.CleansedFraction, 0.15f, "the valley does not start taken");
            Assert.AreEqual(0, _context.Game.CleansedRegions, "a region starts cleansed");
            Assert.AreEqual(0, WorldLayout.RegionAt(_context.Game.Commander.position), "the commander does not start in the first region");
            Assert.IsFalse(_context.Arena.IsWallOpen(0), "the first wall starts open");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ForceCleanseRegion_First_WakesTheCystWallButLeavesItClosed()
        {
            var game = _context.Game;
            var walls = game.Walls;
            Assert.IsNotNull(walls, "the cyst walls were not set up");
            game.ForceCleanseRegion(0);
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (!(walls.State(0).Awake && _context.Rust.CleansedFraction > 0.2f && simulated > 12f) && simulated < CleanseSimSeconds && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.AreEqual(1, game.CleansedRegions, "the region did not count as cleansed");
            Assert.IsTrue(walls.State(0).Awake, "the cyst wall did not wake");
            Assert.IsFalse(_context.Arena.IsWallOpen(0), "the cyst wall opened without a strike");
            Assert.Greater(_context.Rust.CleansedFraction, 0.2f, "the land did not turn clean");
            Assert.IsFalse(walls.State(1).Awake, "the cleanse woke the next wall too");
        }

        [UnityTest]
        public IEnumerator CystWall_StruckOnEveryPulse_Opens()
        {
            var game = _context.Game;
            var walls = game.Walls;
            game.ForceCleanseRegion(0);
            var cyst = CystWallLayout.Cyst(0, 0);
            var origin = cyst - Vector2.up * 1.6f;
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (!_context.Arena.IsWallOpen(0) && simulated < CleanseSimSeconds + 20f && Time.realtimeSinceStartup < guard)
            {
                if (walls.State(0).Pulsing)
                {
                    walls.Strike(origin, Vector2.up, 2.6f, 120f);
                }
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.IsTrue(_context.Arena.IsWallOpen(0), "the cyst wall did not open after its pulse hits");
            Assert.IsFalse(_context.Arena.IsWallOpen(1), "breaking the first wall opened the next one");
        }

        [UnityTest]
        public IEnumerator ForceCleanseRegion_First_SurvivorsJoinTheArmy()
        {
            var game = _context.Game;
            var before = game.AliveAllies;
            game.ForceCleanseRegion(0);
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (!(game.AliveAllies > before && SurvivorStands()) && simulated < CleanseSimSeconds && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.IsTrue(SurvivorStands(), "no peasant came out of the ruins");
            Assert.Greater(game.AliveAllies, before, "the survivors did not join the army");
        }

        [UnityTest]
        public IEnumerator Army_OnLoad_CommanderAndAlliesStand()
        {
            var game = _context.Game;
            Assert.IsNotNull(game.Commander, "no commander anchor");
            var card = ActiveCard(game.Commander);
            Assert.IsNotNull(card, "the commander has no visible card");
            Assert.AreEqual(UnitKind.Commander, card.Kind, "the commander does not start as the knight");
            Assert.GreaterOrEqual(game.AliveAllies, 3, "the starting allies are missing");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Horde_FirstSeconds_EnemiesSpawn()
        {
            var game = _context.Game;
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (game.AliveEnemies == 0 && simulated < 10f && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            Assert.Greater(game.AliveEnemies, 0, "no enemy came out of the mouths");
        }

        [UnityTest]
        public IEnumerator ForceNight_TrueThenFalse_CommanderTurnsWolfAndBack()
        {
            var game = _context.Game;
            game.ForceNight(true);
            yield return null;
            Assert.IsTrue(game.IsNight, "ForceNight(true) did not start the night");
            Assert.AreEqual(UnitKind.Wolf, ActiveCard(game.Commander).Kind, "the commander did not become the wolf");
            game.ForceNight(false);
            yield return null;
            Assert.IsFalse(game.IsNight, "ForceNight(false) did not bring the day");
            Assert.AreEqual(UnitKind.Commander, ActiveCard(game.Commander).Kind, "the wolf did not turn back into the knight");
        }

        [UnityTest]
        public IEnumerator Play_SixSeconds_LogsNoErrors()
        {
            var startFrame = Time.frameCount;
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (simulated < 6f && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
            }
            LogAssert.NoUnexpectedReceived();
            Assert.Greater(Time.frameCount - startFrame, 30, "the demo ran too few frames");
            Assert.IsNotNull(ActiveCard(_context.Game.Commander), "the commander vanished");
        }

        [UnityTest]
        public IEnumerator Blight_OnPlay_SensesTheLivingAndTakesTheFire()
        {
            var clock = Shader.GetGlobalVector("_BlightClock").x;
            yield return null;
            yield return null;
            Assert.Greater(Shader.GetGlobalVector("_BlightSense").x, 0f, "the blight senses no living unit");
            Assert.Greater(Shader.GetGlobalVector("_BlightClock").x, clock, "the blight clock does not run");
            var mouths = Shader.GetGlobalVectorArray("_BlightMouths");
            var beating = 0;
            for (var i = 0; i < mouths.Length; i++)
            {
                if (mouths[i].w > 0f)
                {
                    beating++;
                }
            }
            Assert.Greater(beating, 0, "no mouth drives the heartbeat");
            var burnAt = Time.time;
            _context.Rust.Scorch(_context.Game.Commander.position, 1.5f);
            yield return null;
            yield return null;
            var fire = Shader.GetGlobalVectorArray("_BlightFire");
            var lit = false;
            for (var i = 0; i < fire.Length; i++)
            {
                lit |= fire[i].z > 0f && fire[i].w >= burnAt - 0.01f;
            }
            Assert.IsTrue(lit, "a scorch never reached the flesh shader");
        }

        [UnityTest]
        public IEnumerator Blight_Aldeia_GrowthClimbsTheHousesUnderAHeldGloom()
        {
            yield return null;
            Assert.Greater(BlightGrowth.VillageClimbCount, 8, "the growth does not climb the village");
            Assert.Greater(BlightGrowth.ClimbCount, BlightGrowth.VillageClimbCount, "nothing climbs outside the village");
            Assert.Greater(Shader.GetGlobalVector("_BlightGloom").w, 0.9f, "the village is not held in gloom");
            Assert.Greater(Shader.GetGlobalVector("_BlightHeave").x, 0.1f, "the masses do not heave");
        }

        [UnityTest]
        public IEnumerator Objective_OnLoad_PointsAtTheFirstMouth()
        {
            yield return null;
            var objective = _context.Game.Objective;
            Assert.IsTrue(objective.Exists, "the game names no mouth to burn");
            Assert.AreEqual(0, objective.Region, "the first goal is not the Campos mouth");
            Assert.AreEqual(1f, objective.Health01, 1e-4f, "the mouth starts wounded");
            Assert.Greater(objective.Distance, 1f, "the commander starts inside the mouth");
            Assert.Less(Vector3.Distance(objective.Position, WorldLayout.MouthPosition(0)), 0.01f, "the goal sits away from the mouth");
        }

        [UnityTest]
        public IEnumerator Choice_OnLoad_OffersTheThreeRecruitsWithTheirStats()
        {
            yield return null;
            var game = _context.Game;
            Assert.AreEqual(3, game.OptionCount, "the choice does not offer three recruits");
            Assert.AreEqual(UnitKind.Templar, game.Option(0).Kind);
            Assert.AreEqual(UnitKind.Crossbowman, game.Option(1).Kind);
            Assert.AreEqual(UnitKind.Chaplain, game.Option(2).Kind);
            Assert.Greater(game.Option(0).Health, game.Option(1).Health, "the templar is not the toughest recruit");
            Assert.Greater(game.Option(1).Reach, game.Option(0).Reach, "the crossbowman does not shoot farther than the templar swings");
        }

        [UnityTest]
        public IEnumerator Fall_First_AManDiesCoveringHimAndHeRises()
        {
            yield return null;
            var game = _context.Game;
            var control = game.GetComponent<CommanderControl>();
            var men = game.AliveAllies;
            game.CommanderDowned(Vector2.right);
            Assert.AreEqual(men - 1, game.AliveAllies, "no man died covering the fallen commander");
            Assert.AreEqual(1, game.Run.Falls);
            Assert.AreEqual(1, game.Run.MenLost);
            Assert.IsFalse(game.Run.Over, "the first fall ended the run");
            var deadline = Time.realtimeSinceStartup + 20f;
            while (control.IsDown && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(control.IsDown, "the commander never rose");
        }

        [UnityTest]
        public IEnumerator Fall_Third_EndsTheRunAndStopsTheHorde()
        {
            yield return null;
            var game = _context.Game;
            var control = game.GetComponent<CommanderControl>();
            for (var fall = 0; fall < 2; fall++)
            {
                game.CommanderDowned(Vector2.right);
                var deadline = Time.realtimeSinceStartup + 20f;
                while (control.IsDown && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }
                Assert.IsFalse(control.IsDown, "the commander never rose");
            }
            game.CommanderDowned(Vector2.right);
            yield return null;
            var run = game.Run;
            Assert.IsTrue(run.Over, "the third fall did not end the run");
            Assert.IsFalse(run.Won, "a lost run reads as won");
            Assert.AreEqual(3, run.Falls);
            Assert.IsTrue(control.StaysDown, "the commander rose after the last fall");
            Assert.Less(Time.timeScale, 0.2f, "the field did not freeze on the end");
            Assert.IsTrue(game.Spared(control.Unit), "the horde can still hit the commander after the end");
        }

        [UnityTest]
        public IEnumerator Gains_EachKind_ReachTheCommanderAndOutlastTheWolf()
        {
            yield return null;
            var control = _context.Game.GetComponent<CommanderControl>();
            control.BecomeWolf(false);
            var wolfHealth = control.Unit.MaxHealth;
            control.BecomeMan(false);
            var manHealth = control.Unit.MaxHealth;
            var reach = control.Reach;
            var dash = control.DashCooldown;
            var chain = control.ChainLength;
            control.ApplyGain(CommanderGain.Reach);
            control.ApplyGain(CommanderGain.Dash);
            control.ApplyGain(CommanderGain.Strike);
            control.ApplyGain(CommanderGain.Vigor);
            Assert.AreEqual(reach + GainPlan.ReachStep, control.Reach, 1e-4f, "the reach gain did not reach the sword");
            Assert.AreEqual(dash - GainPlan.DashStep, control.DashCooldown, 1e-4f, "the dash gain did not shorten the cooldown");
            Assert.AreEqual(chain + 1, control.ChainLength, "the strike gain did not lengthen the chain");
            Assert.AreEqual(manHealth + GainPlan.VigorStep, control.Unit.MaxHealth, 1e-3f, "the vigor gain did not raise his health");
            control.BecomeWolf(false);
            Assert.AreEqual(wolfHealth + GainPlan.VigorStep, control.Unit.MaxHealth, 1e-3f, "the wolf lost the vigor gain");
            control.BecomeMan(false);
            Assert.AreEqual(manHealth + GainPlan.VigorStep, control.Unit.MaxHealth, 1e-3f, "the man lost the vigor gain after the wolf");
            Assert.AreEqual(reach + GainPlan.ReachStep, control.Reach, 1e-4f, "the reach gain did not survive the wolf");
        }

        [UnityTest]
        public IEnumerator Reload_AfterALostRun_StartsAFreshRunAtFullSpeed()
        {
            yield return null;
            _context.Game.EndRun(false);
            yield return null;
            Assert.IsTrue(_context.Game.Run.Over, "the run did not end");
            Assert.Less(Time.timeScale, 0.2f, "the end did not hold the field");
            var unload = SceneManager.UnloadSceneAsync(_scene);
            while (!unload.isDone)
            {
                yield return null;
            }
            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            while (!load.isDone)
            {
                yield return null;
            }
            _scene = SceneManager.GetSceneByName(SceneName);
            SceneManager.SetActiveScene(_scene);
            var bootstrap = FindBootstrap();
            Assert.IsNotNull(bootstrap, "the reloaded scene has no TechDemoBootstrap");
            var deadline = Time.realtimeSinceStartup + LoadTimeout;
            while (bootstrap.Context == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            _context = bootstrap.Context;
            Assert.IsNotNull(_context, "the reloaded bootstrap never built its context");
            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }
            var run = _context.Game.Run;
            Assert.IsFalse(run.Over, "the reloaded run starts over");
            Assert.AreEqual(0, run.Falls, "the falls carried over");
            Assert.AreEqual(1f, Time.timeScale, 0.05f, "the reloaded world runs slow");
            Assert.AreEqual(_fixedDeltaTime, Time.fixedDeltaTime, 1e-5f, "the physics step stayed scaled");
        }

        [UnityTest]
        public IEnumerator LostRun_RestartInput_ShowsTheEndThenStartsAFreshRunThatTeachesAgain()
        {
            yield return null;
            var game = _context.Game;
            var control = game.GetComponent<CommanderControl>();
            var lessons = FindDeep(game.transform, "Lessons");
            Assert.IsNotNull(lessons, "the hud has no lessons");
            Assert.AreEqual(LessonStack.Count, lessons.childCount, "the hud does not hold one row per lesson");
            for (var i = 0; i < LessonStack.Count; i++)
            {
                Assert.IsTrue(lessons.GetChild(i).gameObject.activeSelf, "lesson " + i + " left before the player did anything");
            }
            yield return Learn(game, lessons, LessonStack.Move, Vector2.right, false, false);
            yield return Learn(game, lessons, LessonStack.Strike, Vector2.zero, true, false);
            yield return Learn(game, lessons, LessonStack.Dash, Vector2.zero, false, true);
            var mouth = game.MouthCenter(0);
            game.StrikeMouths(mouth + Vector2.left * 1.5f, Vector2.right, 3f, 140f, 50f);
            var taught = Time.realtimeSinceStartup + 5f;
            while (lessons.GetChild(LessonStack.Goal).gameObject.activeSelf && Time.realtimeSinceStartup < taught)
            {
                yield return null;
            }
            Assert.IsFalse(lessons.GetChild(LessonStack.Goal).gameObject.activeSelf, "the goal lesson stayed after the mouth was struck");
            for (var fall = 0; fall < 2; fall++)
            {
                game.CommanderDowned(Vector2.right);
                var deadline = Time.realtimeSinceStartup + 20f;
                while (control.IsDown && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }
                Assert.IsFalse(control.IsDown, "the commander never rose");
            }
            game.CommanderDowned(Vector2.right);
            for (var frame = 0; frame < 30; frame++)
            {
                yield return null;
            }
            Assert.IsTrue(game.Run.Over, "the third fall did not end the run");
            var end = FindDeep(game.transform, "Run End");
            Assert.IsNotNull(end, "the hud has no end screen");
            Assert.IsTrue(end.gameObject.activeSelf, "the lost run shows no end screen");
            Assert.AreEqual(GameText.RunLost, end.Find("Headline").GetComponent<Text>().text);
            Assert.AreEqual(string.Format(CultureInfo.InvariantCulture, GameText.RunLostFallsFormat, 3), end.Find("Detail").GetComponent<Text>().text);
            Assert.IsFalse(string.IsNullOrEmpty(end.Find("Restart").GetComponent<Text>().text), "the end screen does not say how to start again");
            Assert.AreEqual(0f, lessons.gameObject.GetComponent<CanvasGroup>().alpha, 1e-4f, "the lessons stay on screen over the end");
            KeepRunner();
            game.Input.Feed(Vector2.zero, false, false, true);
            var gone = Time.realtimeSinceStartup + LoadTimeout;
            while (game != null && Time.realtimeSinceStartup < gone)
            {
                yield return null;
            }
            Assert.IsTrue(game == null, "the restart input did not restart the run");
            _scene = SceneManager.GetSceneByName(SceneName);
            Assert.IsTrue(_scene.IsValid() && _scene.isLoaded, "the restart input did not load the demo again");
            var bootstrap = FindBootstrap();
            Assert.IsNotNull(bootstrap, "the restarted scene has no TechDemoBootstrap");
            var built = Time.realtimeSinceStartup + LoadTimeout;
            while (bootstrap.Context == null && Time.realtimeSinceStartup < built)
            {
                yield return null;
            }
            _context = bootstrap.Context;
            Assert.IsNotNull(_context, "the restarted bootstrap never built its context");
            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }
            var run = _context.Game.Run;
            Assert.IsFalse(run.Over, "the restarted run starts over");
            Assert.AreEqual(0, run.Falls, "the falls carried over");
            Assert.AreEqual(1f, Time.timeScale, 0.05f, "the restarted world runs slow");
            var fresh = FindDeep(_context.Game.transform, "Lessons");
            for (var i = 0; i < LessonStack.Count; i++)
            {
                Assert.IsTrue(fresh.GetChild(i).gameObject.activeSelf, "the restarted run skipped lesson " + i);
            }
            Assert.IsFalse(FindDeep(_context.Game.transform, "Run End").gameObject.activeSelf, "the end screen came back with the new run");
        }

        [UnityTest]
        public IEnumerator Dodge_DashThroughAMarkedBlow_CountsOnceInsideTheInvulnerableWindow()
        {
            yield return null;
            var game = _context.Game;
            var control = game.GetComponent<CommanderControl>();
            var unit = control.Unit;
            var start = unit.Position;
            var blow = ThreatArea.Disc(start, 1.2f);
            Assert.IsFalse(game.Dodged(blow), "a blow counted as dodged without a dash");
            game.Input.Feed(Vector2.right, false, true, false);
            var deadline = Time.realtimeSinceStartup + 5f;
            while (!control.IsDashing && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(control.IsDashing, "the dash never started");
            var opened = Time.time;
            Assert.IsTrue(unit.Invulnerable, "the dash is not invulnerable");
            Assert.IsFalse(game.Dodged(ThreatArea.Disc(start + new Vector2(0f, 6f), 1f)), "a blow that covered neither end of the dash counted");
            Assert.IsTrue(game.Dodged(blow), "a blow over the dash start was not dodged");
            Assert.AreEqual(1, control.Dodges);
            Assert.IsFalse(game.Dodged(blow), "one dash dodged twice");
            Assert.AreEqual(1, control.Dodges);
            while (unit.Invulnerable && Time.time < opened + 1f)
            {
                Assert.Less(Time.time - opened, 0.22f + Time.deltaTime + 1e-3f, "the dash stayed invulnerable after its window");
                yield return null;
            }
            Assert.IsFalse(unit.Invulnerable, "the dash never lost its invulnerability");
            Assert.GreaterOrEqual(Time.time - opened, 0.22f - 1e-3f, "the invulnerability ended before the window closed");
        }

        [UnityTest]
        public IEnumerator Loop_OnLoad_CutFeaturesStayOutOfPlay()
        {
            yield return null;
            yield return null;
            var game = _context.Game;
            var control = game.GetComponent<CommanderControl>();
            Assert.IsFalse(game.IsNight, "the run starts at night");
            Assert.IsFalse(control.IsWolf, "the commander starts as the wolf");
            var cards = game.Commander.GetComponentsInChildren<CardActor>(true);
            for (var i = 0; i < cards.Length; i++)
            {
                Assert.AreNotEqual(UnitKind.Wolf, cards[i].Kind, "the wolf was built for a run that never calls him");
            }
            var survivor = game.Survivor;
            Assert.IsTrue(survivor != null, "the game made no survivor component");
            Assert.AreEqual(SurvivorStage.Gone, survivor.Stage, "a villager is held in the Aldeia cocoon");
            Assert.IsTrue(survivor.Man == null, "the held villager's card was built");
            Assert.IsTrue(survivor.Cocoon == null, "the Aldeia cocoon was built");
        }

        [UnityTest]
        public IEnumerator PropYard_EveryPropShattered_ChunksStayPooledAndEverythingComesBack()
        {
            yield return null;
            var yard = _context.Arena.Yard;
            var debris = FindDeep(_context.Arena.transform, "Debris");
            Assert.IsNotNull(debris, "the arena has no debris pool");
            Assert.Greater(yard.Count, 7, "too few props to drain a chunk pool");
            Assert.AreEqual(0, yard.BrokenCount, "props start broken");
            Assert.AreEqual(0, yard.LiveChunks, "chunks are live before anything broke");
            var first = yard.PropAt(0);
            yard.Shatter(first, Vector3.forward, 5f);
            Assert.IsTrue(first.Broken, "the shattered prop is not broken");
            Assert.IsFalse(first.Root.activeSelf, "the shattered prop is still on the field");
            Assert.AreEqual(1, yard.BrokenCount);
            Assert.AreEqual(ActiveChildren(debris), yard.LiveChunks, "the live list and the active chunks disagree");
            Assert.Greater(yard.LiveChunks, 0, "the shattered prop threw no chunks");
            for (var i = 1; i < yard.Count; i++)
            {
                yard.Shatter(yard.PropAt(i), Vector3.forward, 5f);
            }
            Assert.AreEqual(yard.Count, yard.BrokenCount, "a prop did not break");
            Assert.AreEqual(ActiveChildren(debris), yard.LiveChunks, "a drained pool left a chunk out of the live list");
            Assert.LessOrEqual(yard.LiveChunks, debris.childCount, "more live chunks than the pool holds");
            yard.Tick(0.5f);
            Assert.AreEqual(ActiveChildren(debris), yard.LiveChunks, "a tick lost track of a chunk");
            for (var i = 0; i < 200; i++)
            {
                yard.Tick(0.5f);
            }
            Assert.AreEqual(0, yard.BrokenCount, "a prop never came back");
            Assert.AreEqual(0, yard.LiveChunks, "a chunk never sank");
            Assert.AreEqual(0, ActiveChildren(debris), "a retired chunk stayed on the field");
            for (var i = 0; i < yard.Count; i++)
            {
                Assert.IsFalse(yard.PropAt(i).Broken, "prop " + i + " is still broken");
                Assert.IsTrue(yard.PropAt(i).Root.activeSelf, "prop " + i + " did not come back");
            }
            yard.Shatter(first, Vector3.back, 5f);
            yard.RestoreAll();
            Assert.AreEqual(0, yard.BrokenCount, "RestoreAll left a prop broken");
            Assert.IsTrue(first.Root.activeSelf, "RestoreAll did not bring the prop back");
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

        private static int ActiveChildren(Transform root)
        {
            var active = 0;
            for (var i = 0; i < root.childCount; i++)
            {
                active += root.GetChild(i).gameObject.activeSelf ? 1 : 0;
            }
            return active;
        }

        private static IEnumerator Learn(DemoGame game, Transform lessons, int lesson, Vector2 move, bool attack, bool dash)
        {
            var row = lessons.GetChild(lesson).gameObject;
            game.Input.Feed(move, attack, dash, false);
            var deadline = Time.realtimeSinceStartup + 5f;
            while (row.activeSelf && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsFalse(row.activeSelf, "lesson " + lesson + " stayed after the player did it");
            for (var i = lesson + 1; i < LessonStack.Count; i++)
            {
                Assert.IsTrue(lessons.GetChild(i).gameObject.activeSelf, "lesson " + i + " left with lesson " + lesson);
            }
        }

        private void KeepRunner()
        {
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
                    if (RunsTheTests(roots[i]))
                    {
                        Object.DontDestroyOnLoad(roots[i]);
                        _pinned.Add(roots[i]);
                    }
                }
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }
            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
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

        private static bool SurvivorStands()
        {
            var cards = Object.FindObjectsByType<CardActor>();
            for (var i = 0; i < cards.Length; i++)
            {
                if ((cards[i].Kind == UnitKind.Aldeao || cards[i].Kind == UnitKind.Aldea) && !cards[i].IsDead)
                {
                    return true;
                }
            }
            return false;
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
