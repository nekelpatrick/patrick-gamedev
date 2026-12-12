using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class Beacon
    {
        private const float IgniteSeconds = 1.8f;
        private const float BannerOffset = 1.9f;

        private static readonly Vector2[] _basketProfile =
        {
            new Vector2(0f, 2.5f), new Vector2(0.16f, 2.5f), new Vector2(0.3f, 2.56f), new Vector2(0.42f, 2.75f),
            new Vector2(0.48f, 2.92f), new Vector2(0.48f, 2.92f), new Vector2(0.44f, 2.95f), new Vector2(0.44f, 2.95f),
            new Vector2(0.4f, 2.84f), new Vector2(0.28f, 2.68f), new Vector2(0f, 2.66f)
        };

        private readonly GameObject _root;
        private readonly FireSpot _fire;
        private readonly ParticleSystem _embers;
        private readonly ObstacleSet _obstacles;
        private readonly int _blockFrom;
        private readonly int _blockTo;
        private readonly float[] _blockRadii;
        private BannerCloth _bannerA;
        private BannerCloth _bannerB;
        private float _time;

        private Beacon(GameObject root, FireSpot fire, ParticleSystem embers, ObstacleSet obstacles, int blockFrom, int blockTo, float[] radii)
        {
            _root = root;
            _fire = fire;
            _embers = embers;
            _obstacles = obstacles;
            _blockFrom = blockFrom;
            _blockTo = blockTo;
            _blockRadii = radii;
        }

        public bool Lit { get; private set; }

        public Vector3 Position { get; private set; }

        public static Beacon Create(ArenaKit kit, Vector3 foot, int seed)
        {
            var random = new SeededRandom(seed);
            var root = kit.Group("Beacon", kit.DynamicRoot);
            root.position = foot;
            var materials = kit.Materials;
            var mesh = kit.Mesh;
            mesh.Begin(3);
            mesh.Tile(0.9f);
            mesh.Place(foot);
            mesh.Submesh(0);
            mesh.Beam(new Vector3(0f, -0.3f, 0f), new Vector3(0f, 2.55f, 0f), 0.2f, 0.16f);
            mesh.Beam(new Vector3(-0.55f, 0f, 0.3f), new Vector3(0f, 0.85f, 0f), 0.11f, 0.09f);
            mesh.Beam(new Vector3(0.5f, 0f, 0.35f), new Vector3(0f, 0.8f, 0f), 0.11f, 0.09f);
            mesh.Beam(new Vector3(0.05f, 0f, -0.6f), new Vector3(0f, 0.9f, 0f), 0.11f, 0.09f);
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * BannerOffset;
                mesh.Beam(new Vector3(x, -0.3f, 0f), new Vector3(x + side * 0.05f, 3.7f, 0f), 0.13f, 0.1f);
                mesh.Beam(new Vector3(x - 0.55f, 3.55f, -0.05f), new Vector3(x + 0.55f, 3.55f, -0.05f), 0.07f, 0.07f);
                mesh.Submesh(1);
                mesh.Spike(new Vector3(x + side * 0.05f, 3.7f, 0f), Vector3.up, 0.35f, 0.06f, 0f, 4, 0.7f, false);
                mesh.Submesh(0);
            }
            mesh.Submesh(1);
            mesh.Lathe(_basketProfile, 12, true, 0f);
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Mathf.PI * 0.25f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                mesh.Beam(direction * 0.42f + Vector3.up * 2.75f, direction * 0.5f + Vector3.up * 3.22f, 0.04f, 0.03f);
            }
            mesh.Submesh(2);
            for (var i = 0; i < 6; i++)
            {
                var angle = i * 1.05f + 0.4f;
                mesh.Rock(new Vector3(Mathf.Cos(angle) * 0.2f, 2.86f, Mathf.Sin(angle) * 0.2f), new Vector3(0.12f, 0.08f, 0.12f), seed + i, 0.35f, 0.5f);
            }
            mesh.Place(Vector3.zero);
            kit.Piece("Beacon Post", root, Vector3.zero, Quaternion.identity, mesh.ToMesh("Beacon Post"), ArenaMaterials.Set(materials.WoodDark, materials.Iron, materials.StoneBlack), true, false);
            var fire = FireSpot.Create(kit, root, foot + Vector3.up * 3f, 0.85f, kit.BrazierIntensity * 1.2f, kit.BrazierRange * 1.15f, false, 0.55f);
            fire.Level = 0f;
            var embers = ParticleKit.Embers(root, foot + Vector3.up * 3.1f, 0.8f, 9f, 0.3f, 1.7f, materials.FxEmber);
            ParticleKit.SetRate(embers, 0f);
            var beacon = new Beacon(root.gameObject, fire, embers, kit.Obstacles, kit.Obstacles.Count, kit.Obstacles.Count + 3, new[] { 0.45f, 0.3f, 0.3f });
            kit.Obstacles.Add(foot, 0.45f);
            kit.Obstacles.Add(foot + new Vector3(-BannerOffset, 0f, 0f), 0.3f);
            kit.Obstacles.Add(foot + new Vector3(BannerOffset, 0f, 0f), 0.3f);
            kit.Obstacles.Disable(beacon._blockFrom, beacon._blockTo);
            beacon._bannerA = BannerCloth.Create(kit, root, foot + new Vector3(-BannerOffset, 3.5f, -0.12f), Quaternion.Euler(0f, random.Range(-6f, 6f), 0f), 0.95f, 1.6f, null, new Vector3(0.8f, 0f, 1.9f));
            beacon._bannerB = BannerCloth.Create(kit, root, foot + new Vector3(BannerOffset, 3.5f, -0.12f), Quaternion.Euler(0f, random.Range(-6f, 6f), 0f), 0.95f, 1.6f, null, new Vector3(0.8f, 0f, 1.9f));
            beacon.Position = foot;
            root.gameObject.SetActive(false);
            return beacon;
        }

        public void Light()
        {
            if (Lit)
            {
                return;
            }
            Lit = true;
            _time = 0f;
            _root.SetActive(true);
            _obstacles.Enable(_blockFrom, _blockTo, _blockRadii);
            if (_embers != null)
            {
                _embers.Emit(60);
                ParticleKit.SetRate(_embers, 9f);
            }
        }

        public void Tick(float deltaTime, float time, float night)
        {
            if (!Lit)
            {
                return;
            }
            if (_time < IgniteSeconds)
            {
                _time += deltaTime;
                var t = Mathf.Clamp01(_time / IgniteSeconds);
                _fire.Level = t < 0.2f ? t * 7f : Mathf.Lerp(1.4f, 1f, (t - 0.2f) / 0.8f);
            }
            _fire.Tick(time, night);
            _bannerA.Tick(time);
            _bannerB.Tick(time);
        }
    }
}
