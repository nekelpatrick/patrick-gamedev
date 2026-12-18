using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public sealed class Beacon
    {
        private const float IgniteSeconds = 1.8f;
        private const float FireHeight = 1.25f;

        private static readonly Vector3[] BannerFeet = { new Vector3(-0.95f, 0f, 0.9f), new Vector3(0.75f, 0f, 1.45f) };
        private static readonly float[] BannerTops = { 3.7f, 3.3f };

        private static readonly Vector2[] BasketProfile =
        {
            new Vector2(0f, 0.75f), new Vector2(0.16f, 0.75f), new Vector2(0.3f, 0.81f), new Vector2(0.42f, 1f),
            new Vector2(0.48f, 1.17f), new Vector2(0.48f, 1.17f), new Vector2(0.44f, 1.2f), new Vector2(0.44f, 1.2f),
            new Vector2(0.4f, 1.09f), new Vector2(0.28f, 0.93f), new Vector2(0f, 0.91f)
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
            mesh.Beam(new Vector3(0f, -0.3f, 0f), new Vector3(0f, 0.8f, 0f), 0.2f, 0.16f);
            mesh.Beam(new Vector3(-0.55f, 0f, 0.3f), new Vector3(0f, 0.85f, 0f), 0.11f, 0.09f);
            mesh.Beam(new Vector3(0.5f, 0f, 0.35f), new Vector3(0f, 0.8f, 0f), 0.11f, 0.09f);
            mesh.Beam(new Vector3(0.05f, 0f, -0.6f), new Vector3(0f, 0.9f, 0f), 0.11f, 0.09f);
            for (var b = 0; b < BannerFeet.Length; b++)
            {
                var pole = BannerFeet[b];
                var top = BannerTops[b];
                mesh.Beam(pole + Vector3.down * 0.3f, pole + Vector3.up * top, 0.13f, 0.1f);
                mesh.Beam(pole + new Vector3(-0.55f, top - 0.15f, -0.05f), pole + new Vector3(0.55f, top - 0.15f, -0.05f), 0.07f, 0.07f);
                mesh.Submesh(1);
                mesh.Spike(pole + Vector3.up * top, Vector3.up, 0.35f, 0.06f, 0f, 4, 0.7f, false);
                mesh.Submesh(0);
            }
            mesh.Submesh(1);
            mesh.Lathe(BasketProfile, 12, true, 0f);
            mesh.Submesh(2);
            for (var i = 0; i < 6; i++)
            {
                var angle = i * 1.05f + 0.4f;
                mesh.Rock(new Vector3(Mathf.Cos(angle) * 0.2f, 1.11f, Mathf.Sin(angle) * 0.2f), new Vector3(0.12f, 0.08f, 0.12f), seed + i, 0.35f, 0.5f);
            }
            mesh.Place(Vector3.zero);
            kit.Piece("Beacon Post", root, Vector3.zero, Quaternion.identity, mesh.ToMesh("Beacon Post"), ArenaMaterials.Set(materials.WoodDark, materials.Iron, materials.StoneBlack), true, false);
            var fire = FireSpot.Create(kit, root, foot + Vector3.up * FireHeight, 0.85f, kit.BrazierIntensity, kit.BrazierRange * 1.15f, false, 0.55f);
            fire.Level = 0f;
            var embers = ParticleKit.Embers(root, foot + Vector3.up * (FireHeight + 0.1f), 0.8f, 9f, 0.3f, 1.7f, materials.FxEmber);
            ParticleKit.SetRate(embers, 0f);
            var beacon = new Beacon(root.gameObject, fire, embers, kit.Obstacles, kit.Obstacles.Count, kit.Obstacles.Count + 3, new[] { 0.7f, 0.55f, 1.1f });
            kit.Obstacles.Add(foot, 0.7f);
            kit.Obstacles.Add(foot + new Vector3(0f, 0f, -0.75f), 0.55f);
            kit.Obstacles.Add(foot + new Vector3(-0.1f, 0f, 1.15f), 1.1f);
            kit.Obstacles.Disable(beacon._blockFrom, beacon._blockTo);
            beacon._bannerA = BannerCloth.Create(kit, root, foot + BannerFeet[0] + new Vector3(0f, BannerTops[0] - 0.2f, -0.12f), Quaternion.Euler(0f, random.Range(-6f, 6f), 0f), 0.95f, 1.6f, null, new Vector3(0.8f, 0f, 1.9f));
            beacon._bannerB = BannerCloth.Create(kit, root, foot + BannerFeet[1] + new Vector3(0f, BannerTops[1] - 0.2f, -0.12f), Quaternion.Euler(0f, random.Range(-6f, 6f), 0f), 0.95f, 1.6f, null, new Vector3(0.8f, 0f, 1.9f));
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

        public void Tick(float deltaTime, float time, float night, bool near)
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
            _bannerA.Tick(time, near);
            _bannerB.Tick(time, near);
        }
    }
}
