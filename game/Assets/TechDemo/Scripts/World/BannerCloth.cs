using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public sealed class BannerCloth
    {
        private const int Columns = 8;
        private const int Rows = 12;

        private static readonly Vector3 RandomGust = new Vector3(3.5f, 1.2f, 4.5f);

        private readonly Cloth _cloth;
        private readonly Transform _transform;
        private readonly Vector3 _wind;
        private readonly float _seed;

        private BannerCloth(Cloth cloth, Vector3 wind, float seed)
        {
            _cloth = cloth;
            _transform = cloth != null ? cloth.transform : null;
            _wind = wind;
            _seed = seed;
        }

        private bool _still;

        public bool Simulated => _cloth != null;

        public Vector3 Position => _transform != null ? _transform.position : Vector3.zero;

        public static BannerCloth Create(ArenaKit kit, Transform parent, Vector3 topCenter, Quaternion rotation, float width, float height, CapsuleCollider mast, Vector3 wind)
        {
            var host = new GameObject("Banner");
            host.transform.SetParent(parent, false);
            host.transform.SetPositionAndRotation(topCenter, rotation);
            var mesh = kit.Own(BuildMesh(width, height));
            var skinned = host.AddComponent<SkinnedMeshRenderer>();
            skinned.sharedMesh = mesh;
            skinned.updateWhenOffscreen = false;
            skinned.shadowCastingMode = ShadowCastingMode.TwoSided;
            skinned.receiveShadows = true;
            ArenaMaterials.Assign(skinned, ArenaMaterials.Set(kit.Materials.Banner));
            if (!skinned.enabled)
            {
                return new BannerCloth(null, wind, 0f);
            }
            var cloth = host.AddComponent<Cloth>();
            var coefficients = cloth.coefficients;
            if (coefficients == null || coefficients.Length != mesh.vertexCount)
            {
                Object.Destroy(cloth);
                return new BannerCloth(null, wind, 0f);
            }
            var vertices = mesh.vertices;
            for (var i = 0; i < coefficients.Length; i++)
            {
                var depth = -vertices[i].y;
                coefficients[i].maxDistance = depth < 0.02f ? 0f : Mathf.Min(3f, 0.15f + depth * 1.2f);
                coefficients[i].collisionSphereDistance = 0f;
            }
            cloth.coefficients = coefficients;
            cloth.damping = 0.12f;
            cloth.stretchingStiffness = 0.9f;
            cloth.bendingStiffness = 0.22f;
            cloth.useGravity = true;
            cloth.friction = 0.5f;
            cloth.worldVelocityScale = 0f;
            cloth.worldAccelerationScale = 0f;
            cloth.clothSolverFrequency = 120f;
            cloth.sleepThreshold = 0.05f;
            cloth.useTethers = true;
            cloth.externalAcceleration = wind;
            cloth.randomAcceleration = RandomGust;
            if (mast != null)
            {
                cloth.capsuleColliders = new[] { mast };
            }
            return new BannerCloth(cloth, wind, kit.Range(0f, 100f));
        }

        public void Tick(float time)
        {
            Tick(time, true);
        }

        public void Tick(float time, bool near)
        {
            if (_cloth == null)
            {
                return;
            }
            if (!near)
            {
                if (!_still)
                {
                    _still = true;
                    _cloth.randomAcceleration = Vector3.zero;
                    _cloth.externalAcceleration = Vector3.zero;
                }
                return;
            }
            if (_still)
            {
                _still = false;
                _cloth.randomAcceleration = RandomGust;
            }
            var gust = 0.35f + 1.1f * Mathf.PerlinNoise(time * 0.31f, _seed) + 0.35f * Mathf.PerlinNoise(time * 1.7f, _seed + 9.4f);
            _cloth.externalAcceleration = _wind * gust;
        }

        private static Mesh BuildMesh(float width, float height)
        {
            var stride = Columns + 1;
            var vertices = new Vector3[stride * (Rows + 1)];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            for (var r = 0; r <= Rows; r++)
            {
                var t = (float)r / Rows;
                for (var c = 0; c <= Columns; c++)
                {
                    var u = (float)c / Columns;
                    var notch = 1f - Mathf.Abs(u - 0.5f) * 2f;
                    var bottom = height * (1f - 0.24f * notch * notch);
                    var y = -bottom * t;
                    var index = r * stride + c;
                    vertices[index] = new Vector3((u - 0.5f) * width, y, 0f);
                    normals[index] = Vector3.back;
                    uvs[index] = new Vector2(u, 1f + y / height);
                }
            }
            var triangles = new int[Columns * Rows * 6];
            var n = 0;
            for (var r = 0; r < Rows; r++)
            {
                for (var c = 0; c < Columns; c++)
                {
                    var top = r * stride + c;
                    var below = (r + 1) * stride + c;
                    triangles[n++] = below;
                    triangles[n++] = top;
                    triangles[n++] = top + 1;
                    triangles[n++] = below;
                    triangles[n++] = top + 1;
                    triangles[n++] = below + 1;
                }
            }
            var mesh = new Mesh();
            mesh.name = "Banner";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
