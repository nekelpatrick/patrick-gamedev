using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechDemo.Tests
{
    public class TechDemoSmokeTests
    {
        private const string SceneName = "TechDemo";
        private const string RunnerAssembly = "UnityEngine.TestRunner";
        private const float LoadTimeout = 30f;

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
            Assert.Greater(_context.Arena.MouthCount, 0, "the arena opened no mouths");
            yield return null;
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
            var deadline = Time.realtimeSinceStartup + 10f;
            while (game.AliveEnemies == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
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
            var deadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            LogAssert.NoUnexpectedReceived();
            Assert.Greater(Time.frameCount - startFrame, 30, "the demo ran too few frames");
            Assert.IsNotNull(ActiveCard(_context.Game.Commander), "the commander vanished");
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
