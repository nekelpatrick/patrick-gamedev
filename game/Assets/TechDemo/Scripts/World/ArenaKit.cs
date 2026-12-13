using System.Collections.Generic;
using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class ArenaKit
    {
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly List<Object> _owned = new List<Object>(256);
        private readonly HashSet<Mesh> _padded = new HashSet<Mesh>();

        public ArenaKit(DemoContext context, ArenaMaterials materials, Transform staticRoot, Transform dynamicRoot, ObstacleSet obstacles, int seed, float cameraPitch)
        {
            Context = context;
            Materials = materials;
            StaticRoot = staticRoot;
            DynamicRoot = dynamicRoot;
            Obstacles = obstacles;
            Seed = seed;
            Random = new SeededRandom(seed);
            CardFacing = Quaternion.Euler(cameraPitch, 0f, 0f);
            Mesh = new MeshBuilder();
            Mesh.Sink = _owned;
            Mesh.Begin(1);
            Mesh.Tile(1f);
            Mesh.Offset(new Vector2(0.5f, 0.5f));
            Mesh.Quad(new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f));
            UnitQuad = Mesh.ToMesh("Arena Quad");
        }

        public DemoContext Context { get; }
        public ArenaMaterials Materials { get; }
        public MeshBuilder Mesh { get; }
        public Transform StaticRoot { get; }
        public Transform DynamicRoot { get; }
        public ObstacleSet Obstacles { get; }
        public SeededRandom Random { get; }
        public int Seed { get; }
        public Quaternion CardFacing { get; }
        public List<FireSpot> Fires { get; } = new List<FireSpot>(12);
        public List<HangingLantern> Lanterns { get; } = new List<HangingLantern>(4);
        public List<ThornMass> Masses { get; } = new List<ThornMass>(64);
        public List<ThornMass> Clusters { get; } = new List<ThornMass>(32);
        public List<ClimbSpot> Climbs { get; } = new List<ClimbSpot>(256);
        public int ClimbGroups { get; private set; }
        public DecalField Decals { get; } = new DecalField();
        public RegionPoints Points { get; } = new RegionPoints();
        public RustChunks Chunks { get; set; }
        public BellSwing Bell { get; set; }
        public BannerCloth Banner { get; set; }
        public float BrazierIntensity { get; set; } = 10f;
        public float BrazierRange { get; set; } = 10f;
        public float TowerIntensity { get; set; } = 42f;
        public float TowerRange { get; set; } = 26f;
        public float LanternIntensity { get; set; } = 5f;
        public float LanternRange { get; set; } = 7f;
        public float MouthIntensity { get; set; } = 13f;
        public float MouthRange { get; set; } = 12f;

        public Mesh UnitQuad { get; }

        public static void Free(Object asset)
        {
            if (asset == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Object.Destroy(asset);
            }
            else
            {
                Object.DestroyImmediate(asset);
            }
        }

        public T Own<T>(T asset) where T : Object
        {
            if (asset != null && !_owned.Contains(asset))
            {
                _owned.Add(asset);
            }
            return asset;
        }

        public void OwnBatchedMeshes(Transform root)
        {
            const string combined = "Combined Mesh";
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (var i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh != null && string.CompareOrdinal(mesh.name, 0, combined, 0, combined.Length) == 0)
                {
                    Own(mesh);
                }
            }
        }

        public void Release()
        {
            for (var i = 0; i < _owned.Count; i++)
            {
                Free(_owned[i]);
            }
            _owned.Clear();
            Materials.Release();
        }

        public float Range(float min, float max)
        {
            return Random.Range(min, max);
        }

        public int ClimbGroup()
        {
            return ClimbGroups++;
        }

        public Vector2 UvJitter()
        {
            return new Vector2(Random.Value(), Random.Value());
        }

        public Transform Group(string name, Transform parent)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            return host.transform;
        }

        public GameObject Piece(string name, Transform parent, Vector3 position, Quaternion rotation, Mesh mesh, Material[] materials, bool castShadows, bool collider)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            host.transform.SetPositionAndRotation(position, rotation);
            var filter = host.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            if (mesh != null && !_padded.Contains(mesh) && BlightMaterials.PadLiving(mesh, materials))
            {
                _padded.Add(mesh);
            }
            var renderer = host.AddComponent<MeshRenderer>();
            ArenaMaterials.Assign(renderer, materials);
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            if (collider)
            {
                var meshCollider = host.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
            }
            return host;
        }

        public Renderer Glow(Transform parent, Vector3 position, Quaternion rotation, float size, Color color)
        {
            if (Materials.FxGlow == null)
            {
                return null;
            }
            var host = new GameObject("Glow");
            host.transform.SetParent(parent, false);
            host.transform.SetPositionAndRotation(position, rotation);
            host.transform.localScale = new Vector3(size, size, size);
            var filter = host.AddComponent<MeshFilter>();
            filter.sharedMesh = UnitQuad;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Materials.FxGlow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Tint(renderer, color);
            return renderer;
        }

        public Renderer GlowMesh(string name, Transform parent, Mesh mesh, Color color)
        {
            if (Materials.FxGlow == null || mesh == null)
            {
                return null;
            }
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var filter = host.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Materials.FxGlow;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Tint(renderer, color);
            return renderer;
        }

        public void Tint(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }
            _block.SetColor(ArenaMaterials.BaseColorId, color);
            _block.SetColor(ArenaMaterials.ColorId, color);
            renderer.SetPropertyBlock(_block);
        }

        public Light PointLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range, bool shadows)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            host.transform.position = position;
            var light = host.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (shadows)
            {
                light.shadowStrength = 0.85f;
                light.shadowBias = 0.05f;
                light.shadowNormalBias = 0.4f;
                light.shadowNearPlane = 0.25f;
            }
            return light;
        }
    }
}
