using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core;
using PatrickGamedev.Core.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TechDemo.Tests
{
    public class GravePlayTests
    {
        private const string SceneName = "TechDemo";
        private const string RunnerAssembly = "UnityEngine.TestRunner";
        private const float LoadTimeout = 30f;
        private const float CleanseSimSeconds = 24f;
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
        public IEnumerator Cleanse_FirstRegion_LaysItsDeadInGraves()
        {
            var arena = _context.Arena;
            for (var r = 0; r < WorldLayout.RegionCount; r++)
            {
                Assert.Greater(arena.GraveCount(r), 0, "region " + r + " has no graves waiting for its dead");
                Assert.IsFalse(arena.GravesShown(r), "the graves of region " + r + " show before its cleanse");
            }
            Debug.Log("graves per region: " + arena.GraveCount(0) + ", " + arena.GraveCount(1) + ", " + arena.GraveCount(2) + "; heaps " + arena.HeapCount(0) + ", " + arena.HeapCount(1) + ", " + arena.HeapCount(2));
            _context.Game.ForceCleanseRegion(0);
            var simulated = 0f;
            var guard = Time.realtimeSinceStartup + HangGuard;
            var sawPartial = false;
            while (arena.GravesRaised(0) < arena.GraveCount(0) && simulated < CleanseSimSeconds && Time.realtimeSinceStartup < guard)
            {
                yield return null;
                simulated += Time.deltaTime;
                var raised = arena.GravesRaised(0);
                sawPartial |= raised > 0 && raised < arena.GraveCount(0);
            }
            Assert.IsTrue(arena.GravesShown(0), "the cleansed region shows no graves");
            Assert.AreEqual(arena.GraveCount(0), arena.GravesRaised(0), "not every grave rose within " + CleanseSimSeconds + " s");
            Assert.IsTrue(sawPartial, "the graves all rose in one frame instead of over the next seconds");
            Assert.Greater(simulated, 1f, "the graves rose before the wave could pass");
            for (var h = 0; h < arena.HeapCount(0); h++)
            {
                Assert.AreEqual(1f, arena.HeapBuried(0, h), 1e-3f, "heap " + h + " still lies on the ground");
            }
            Assert.IsFalse(arena.GravesShown(1), "the next region's graves rose with the first");
            Assert.AreEqual(0, arena.GravesRaised(1), "the next region's graves rose with the first");
        }

        [UnityTest]
        public IEnumerator PropFade_Commander_FeedsTheFadeGlobals()
        {
            var arena = _context.Arena;
            Assert.Greater(arena.FadedMaterials, 0, "no prop material can fade");
            var trees = arena.transform.Find("Static/Field Trees");
            Assert.IsNotNull(trees, "the field trees are missing");
            var renderer = trees.GetComponent<MeshRenderer>();
            Assert.IsNotNull(renderer, "the field trees have no renderer");
            Assert.AreEqual(ArenaMaterials.PropFadeShaderName, renderer.sharedMaterial.shader.name, "the trees cannot fade out of the way");
            Assert.IsTrue(renderer.isPartOfStaticBatch, "the fading trees left the static batch");
            yield return null;
            yield return null;
            var commander = _context.Game.Commander;
            var focus = Shader.GetGlobalVector(OccluderFade.FocusId);
            var shape = Shader.GetGlobalVector(OccluderFade.ShapeId);
            Assert.Less(Vector3.Distance(new Vector3(focus.x, focus.y, focus.z), commander.position + Vector3.up * 1.1f), 0.5f, "the fade does not follow the commander");
            Assert.Greater(focus.w, 1f, "the fade cone is too narrow to clear the commander's ring");
            Assert.AreEqual(1f, shape.x, 1e-4f, "the fade is off while the commander stands");
            Assert.Greater(shape.y, 0.5f, "the props barely fade");
            Assert.Less(shape.y, 1f, "the props vanish instead of dithering");
            var banner = arena.transform.Find("Dynamic/Banner");
            var cloth = banner != null ? banner.GetComponentInChildren<Renderer>() : null;
            Assert.IsNotNull(cloth, "the camp banner is missing");
            Assert.AreEqual(ArenaMaterials.PropFadeShaderName, cloth.sharedMaterial.shader.name, "the camp banner cannot fade off the opening fight");
        }

        [UnityTest]
        public IEnumerator PropFade_PropBetweenCameraAndCommander_DithersMostOfItAway()
        {
            yield return null;
            yield return null;
            var camera = _context.CameraRig.Camera;
            var template = Resources.Load<Material>(ArenaMaterials.PropFadePath);
            Assert.IsNotNull(template, "the prop fade material is missing");
            var material = new Material(template);
            material.SetColor("_BaseColor", new Color(1f, 0.05f, 0.05f, 1f));
            material.SetFloat("_Cull", 0f);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            quad.transform.localScale = Vector3.one * 1.2f;
            var shapeGlobal = PlaceBetween(quad.transform, camera);
            var data = camera.GetUniversalAdditionalCameraData();
            var post = data.renderPostProcessing;
            data.renderPostProcessing = false;
            var target = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(320, 180, TextureFormat.RGB24, false);
            try
            {
#if UNITY_EDITOR
                var guard = Time.realtimeSinceStartup + HangGuard;
                Shoot(camera, target, image);
                yield return null;
                while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < guard)
                {
                    Shoot(camera, target, image);
                    yield return null;
                }
                Assert.IsFalse(UnityEditor.ShaderUtil.anythingCompiling, "shaders were still compiling when the prop was shot");
                shapeGlobal = PlaceBetween(quad.transform, camera);
#endif
                quad.SetActive(false);
                var bare = Shoot(camera, target, image);
                quad.SetActive(true);
                Shader.SetGlobalVector(OccluderFade.ShapeId, Vector4.zero);
                var solid = Shoot(camera, target, image);
                Shader.SetGlobalVector(OccluderFade.ShapeId, shapeGlobal);
                var faded = Shoot(camera, target, image);
                var covered = 0;
                var cleared = 0;
                for (var i = 0; i < bare.Length; i++)
                {
                    if (!Differs(bare[i], solid[i]))
                    {
                        continue;
                    }
                    covered++;
                    cleared += Differs(bare[i], faded[i]) ? 0 : 1;
                }
                Assert.Greater(covered, 200, "the test prop does not show between the camera and the commander");
                var share = cleared / (float)covered;
                Assert.Greater(share, 0.5f, "the prop over the commander keeps " + (1f - share) + " of its pixels");
                Assert.Less(share, 0.98f, "the prop vanishes instead of dithering");
            }
            finally
            {
                data.renderPostProcessing = post;
                Shader.SetGlobalVector(OccluderFade.ShapeId, shapeGlobal);
                Object.Destroy(quad);
                Object.Destroy(material);
                Object.Destroy(image);
                target.Release();
                Object.Destroy(target);
            }
        }

        private static Vector4 PlaceBetween(Transform prop, Camera camera)
        {
            var focusGlobal = Shader.GetGlobalVector(OccluderFade.FocusId);
            var eye = camera.transform.position;
            var point = Vector3.Lerp(eye, new Vector3(focusGlobal.x, focusGlobal.y, focusGlobal.z), 0.6f);
            prop.SetPositionAndRotation(point, Quaternion.LookRotation(point - eye));
            return Shader.GetGlobalVector(OccluderFade.ShapeId);
        }

        private static Color32[] Shoot(Camera camera, RenderTexture target, Texture2D image)
        {
            var previousTarget = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = previousTarget;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
            image.Apply(false);
            RenderTexture.active = previous;
            return image.GetPixels32();
        }

        private static bool Differs(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 24;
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
