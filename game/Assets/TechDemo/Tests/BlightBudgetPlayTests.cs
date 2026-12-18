using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechDemo.Tests
{
    public class BlightBudgetPlayTests
    {
        private const string SceneName = "TechDemo";
        private const string RunnerAssembly = "UnityEngine.TestRunner";
        private const float LoadTimeout = 30f;
        private const int TriangleBudget = 5500000;
        private const int SubmeshBudget = 1300;
        private const int RootTriangleBudget = 1500000;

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
        public IEnumerator Blight_OnLoad_StaysInsideTheGeometryBudget()
        {
            yield return null;
            var renderers = 0;
            var submeshes = 0;
            var batched = 0;
            var meshless = 0;
            long triangles = 0;
            long vertices = 0;
            var largest = 0;
            var roots = _scene.GetRootGameObjects();
            for (var r = 0; r < roots.Length; r++)
            {
                var found = roots[r].GetComponentsInChildren<MeshRenderer>(true);
                for (var i = 0; i < found.Length; i++)
                {
                    var renderer = found[i];
                    if (!LivingRenderer(renderer))
                    {
                        continue;
                    }
                    if (renderer.isPartOfStaticBatch)
                    {
                        batched++;
                        continue;
                    }
                    var filter = renderer.GetComponent<MeshFilter>();
                    var mesh = filter != null ? filter.sharedMesh : null;
                    if (mesh == null)
                    {
                        meshless++;
                        continue;
                    }
                    renderers++;
                    var own = 0;
                    for (var s = 0; s < mesh.subMeshCount; s++)
                    {
                        var indices = (int)mesh.GetIndexCount(s);
                        if (indices > 0)
                        {
                            submeshes++;
                            own += indices / 3;
                        }
                    }
                    triangles += own;
                    vertices += mesh.vertexCount;
                    largest = Mathf.Max(largest, own);
                }
            }
            Debug.Log("BLIGHT BUDGET renderers " + renderers + " submeshes " + submeshes + " triangles " + triangles + " vertices " + vertices + " largest " + largest + " masses " + BlightGrowth.MassCount);
            Assert.AreEqual(0, batched, batched + " living blight renderers sit in a static batch, where this budget cannot count them");
            Assert.AreEqual(0, meshless, meshless + " living blight renderers have no mesh to count");
            Assert.Greater(renderers, 0, "no blight renderer was built");
            Assert.Greater(submeshes, 0, "the blight renderers hold no geometry");
            Assert.Greater(triangles, 0, "the blight renderers hold no triangles");
            Assert.LessOrEqual(triangles, TriangleBudget, "the blight geometry is over its triangle budget");
            Assert.LessOrEqual(submeshes, SubmeshBudget, "the blight has more submeshes than its budget");
        }

        [UnityTest]
        public IEnumerator Roots_OnLoad_StayBatchedAndSlowTheTangle()
        {
            yield return null;
            var arena = _context.Arena;
            Assert.IsNotNull(arena, "the demo has no arena");
            var roots = arena.Roots;
            Assert.IsNotNull(roots, "the arena grew no roots");
            Debug.Log(roots.Summary(0, 0));
            Assert.Greater(roots.RendererCount, 0, "the roots have no renderer");
            Assert.LessOrEqual(roots.RendererCount, RootMesher.ChunkCount, "the roots are not batched into chunks");
            Assert.LessOrEqual(roots.TriangleCount, RootTriangleBudget, "the roots are over their triangle budget");
            var network = roots.Network;
            Assert.Greater(network.Thickets.Count, 0, "no thicket was grown");
            var thicket = network.Thickets[0];
            Assert.Less(arena.FootingAt(new Vector2(thicket.x, thicket.y)), 0.95f, "a thicket does not slow");
            var lane = network.Lanes[0];
            Assert.AreEqual(1f, arena.FootingAt(lane.At(lane.Length * 0.5f, out _)), 1e-4f, "a lane slows");
            Assert.AreEqual(1f, arena.FootingAt(new Vector2(WorldLayout.Camp.x, WorldLayout.Camp.z)), 1e-4f, "the camp slows");
        }

        private static bool LivingRenderer(Renderer renderer)
        {
            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++)
            {
                if (BlightMaterials.Living(materials[i]))
                {
                    return true;
                }
            }
            return false;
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
