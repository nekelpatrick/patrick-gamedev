using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechDemo.Tests
{
    public class FilmFlagsPlayTests
    {
        private const string SceneName = "TechDemo";
        private const string RunnerAssembly = "UnityEngine.TestRunner";
        private const float LoadTimeout = 30f;
        private const float HangGuard = 120f;
        private const float ChoiceWait = 4f;
        private const int FirstLevelXp = 40;

        private readonly List<GameObject> _parked = new List<GameObject>();
        private readonly HashSet<GameObject> _before = new HashSet<GameObject>();
        private Scene _previous;
        private Scene _scene;
        private DemoContext _context;
        private float _fixedDeltaTime;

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
            FilmFlags.ClearOverride();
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
        public IEnumerator Focus_Aldeia_HoldsAStillColdCameraOnItsMouth()
        {
            yield return Load(new FilmFlags(AldeiaGloom.Region, false, false));
            var rig = _context.CameraRig;
            Assert.IsTrue(rig.Still, "the focus flag left the follow camera on");
            yield return null;
            yield return null;
            Assert.Less(FlatDistance(rig.FocusPoint, WorldLayout.MouthPosition(AldeiaGloom.Region)), 0.01f, "the camera does not look at the Aldeia's mouth");
            var view = rig.Camera.transform;
            var position = view.position;
            var rotation = view.rotation;
            rig.AddTrauma(1f);
            rig.Kick(Vector3.right, 1f);
            rig.Reveal(WorldLayout.Camp, 2f);
            for (var i = 0; i < 20; i++)
            {
                yield return null;
                Assert.Less((view.position - position).sqrMagnitude, 1e-8f, "the still camera moved");
                Assert.Less(Quaternion.Angle(view.rotation, rotation), 0.001f, "the still camera turned or shook");
            }
            var lighting = _context.Lighting;
            Assert.Less(lighting.Look.Temperature, LightingPalette.Campos.Look.Temperature, "the taken Aldeia is graded warmer than the Campos");
            Assert.Less(lighting.Look.Fog.b - lighting.Look.Fog.r, 0.03f, "the Aldeia fog turned blue");
            Assert.Less(lighting.Mood.Sun.b - lighting.Mood.Sun.r, 0.03f, "the Aldeia's key light turned moon blue");
            Assert.Greater(lighting.Mood.ShadowStrength, LightingPalette.Campos.ShadowStrength, "the Aldeia lost its hard shadows");
            Assert.IsTrue(lighting.DepthOfField, "depth of field went off without the flag");
        }

        [UnityTest]
        public IEnumerator Focus_CamposWithNoDof_StaysWarmAndSharp()
        {
            yield return Load(new FilmFlags(0, true, false));
            var rig = _context.CameraRig;
            Assert.IsTrue(rig.Still, "the focus flag left the follow camera on");
            yield return null;
            yield return null;
            Assert.Less(FlatDistance(rig.FocusPoint, WorldLayout.MouthPosition(0)), 0.01f, "the camera does not look at the Campos mouth");
            var lighting = _context.Lighting;
            Assert.IsFalse(lighting.DepthOfField, "the nodof flag left depth of field on");
            Assert.GreaterOrEqual(lighting.Look.Fog.r, lighting.Look.Fog.b, "the Campos turned cold");
            Assert.Greater(lighting.Look.Exposure, LightingPalette.NightTaken.Exposure + 0.3f, "the taken Campos is graded like night");
        }

        [UnityTest]
        public IEnumerator Focus_StandIn_StartsTheCommanderInTheMouthsReach()
        {
            yield return Load(new FilmFlags(0, true, false, true));
            yield return null;
            var commander = _context.Game.Commander.position;
            var point = FilmFlags.StandInPoint(0);
            Assert.Less(Vector2.Distance(new Vector2(commander.x, commander.z), point), 1f, "the stand-in commander did not start by the Campos mouth");
            Assert.IsTrue(_context.CameraRig.Still, "the stand-in moved the still camera");
            Assert.Less(FlatDistance(_context.CameraRig.FocusPoint, WorldLayout.MouthPosition(0)), 0.01f, "the camera left the mouth for the stand-in");
        }

        [UnityTest]
        public IEnumerator AutoRecruit_LevelUp_RecruitsWithoutTheChoiceScreen()
        {
            yield return Load(new FilmFlags(FilmFlags.NoFocus, false, true));
            var game = _context.Game;
            yield return WaitWarm(game);
            Assert.IsFalse(_context.CameraRig.Still, "the camera stopped following without the focus flag");
            var recruits = game.Recruits;
            var level = game.Level;
            game.GrantXp(FirstLevelXp);
            Assert.Greater(game.Level, level, "the granted xp did not level the commander");
            var deadline = Time.realtimeSinceStartup + ChoiceWait;
            while (game.Recruits == recruits && Time.realtimeSinceStartup < deadline)
            {
                Assert.IsFalse(game.Choosing, "the choice screen opened under autorecruit");
                yield return null;
            }
            Assert.IsFalse(game.Choosing, "the choice screen opened under autorecruit");
            Assert.Greater(game.Recruits, recruits, "autorecruit did not bring a recruit");
        }

        [UnityTest]
        public IEnumerator NoFilmFlags_LevelUp_OpensTheChoiceAndTheCameraFollows()
        {
            yield return Load(FilmFlags.None);
            var game = _context.Game;
            yield return WaitWarm(game);
            var rig = _context.CameraRig;
            Assert.IsFalse(rig.Still, "the camera is still without the focus flag");
            Assert.IsTrue(_context.Lighting.DepthOfField, "depth of field is off without the flag");
            Assert.Less(FlatDistance(rig.FocusPoint, game.Commander.position), 4f, "the camera does not follow the commander");
            var recruits = game.Recruits;
            game.GrantXp(FirstLevelXp);
            var deadline = Time.realtimeSinceStartup + ChoiceWait;
            while (!game.Choosing && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(game.Choosing, "the level up did not open the choice screen");
            Assert.AreEqual(recruits, game.Recruits, "a recruit came before the choice");
        }

        private IEnumerator Load(FilmFlags flags)
        {
            FilmFlags.Override(flags);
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

        private static IEnumerator WaitWarm(DemoGame game)
        {
            var guard = Time.realtimeSinceStartup + HangGuard;
            while (!game.Warmed && Time.realtimeSinceStartup < guard)
            {
                yield return null;
            }
            Assert.IsTrue(game.Warmed, "the card prewarm never finished");
            yield return null;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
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
    }
}
