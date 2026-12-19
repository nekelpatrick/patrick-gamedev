using UnityEngine;

namespace TechDemo
{
    public sealed class AldeiaDusk
    {
        private const float MoonIntensity = 8f;
        private const float MoonRange = 14f;
        private const float FogRate = 9f;
        private const float LiftSeconds = 4f;

        private static readonly Vector3[] _moonSpots =
        {
            new Vector3(-15f, 5.5f, 15f), new Vector3(0.5f, 6f, 20f), new Vector3(17f, 5.5f, 14f),
            new Vector3(-12f, 6f, 31f), new Vector3(-1f, 6f, 41f), new Vector3(21f, 5.5f, 42f)
        };

        private readonly Light[] _moons;
        private readonly ParticleSystem _fog;
        private float _level = 1f;

        private AldeiaDusk(Light[] moons, ParticleSystem fog)
        {
            _moons = moons;
            _fog = fog;
        }

        public float Level => _level;

        public static AldeiaDusk Build(ArenaKit kit)
        {
            var parent = kit.Group("Aldeia Dusk", kit.DynamicRoot);
            var moons = new Light[_moonSpots.Length];
            for (var i = 0; i < moons.Length; i++)
            {
                moons[i] = kit.PointLight("Moon Fill", parent, WorldLayout.Scaled(_moonSpots[i]), AldeiaGloom.MoonFill, MoonIntensity, MoonRange * WorldLayout.Scale, false);
            }
            var center = WorldLayout.RegionCenter(AldeiaGloom.Region);
            var size = new Vector3(WorldLayout.Width - 8f, 0.8f, WorldLayout.RegionDepth - 8f);
            var fog = ParticleKit.FogBank(parent, new Vector3(center.x, 0.55f, center.z), size, FogRate, AldeiaGloom.Fog, kit.Materials.FxSmoke);
            return new AldeiaDusk(moons, fog);
        }

        public void Tick(float deltaTime, bool cleansed)
        {
            var target = cleansed ? AldeiaGloom.CleansedShare : 1f;
            if (Mathf.Approximately(_level, target))
            {
                return;
            }
            _level = Mathf.MoveTowards(_level, target, deltaTime / LiftSeconds);
            for (var i = 0; i < _moons.Length; i++)
            {
                if (_moons[i] != null)
                {
                    _moons[i].intensity = MoonIntensity * _level;
                }
            }
            if (_fog != null)
            {
                ParticleKit.SetRate(_fog, FogRate * _level);
            }
        }
    }
}
