using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class BlightClimb
    {
        public const float MinCoverage = 0.12f;
        public const float NearReach = 6f;
        public const float FarReach = 30f;
        public const float SacSpacing = 0.45f;
        public const int MaxPostSacs = 5;
        private const float Tau = Mathf.PI * 2f;

        public static float Coverage(int region, float mouthDistance)
        {
            var village = region == AldeiaGloom.Region;
            var weight = village ? 1f : (region == WorldLayout.RegionCount - 1 ? 0.72f : 0.5f);
            var floor = village ? 0.6f : 0.35f;
            var t = Mathf.Clamp01((mouthDistance - NearReach) / (FarReach - NearReach));
            var near = 1f - t * t * (3f - 2f * t);
            return Mathf.Clamp01(weight * (floor + (1f - floor) * near));
        }

        public static float Reach(float height, float coverage)
        {
            return height * Mathf.Lerp(0.3f, 0.92f, Mathf.Clamp01(coverage));
        }

        public static int SacCount(float sleeve, float coverage)
        {
            if (sleeve < 0.2f)
            {
                return 1;
            }
            return Mathf.Clamp(Mathf.RoundToInt(sleeve / SacSpacing * Mathf.Lerp(0.6f, 1.3f, Mathf.Clamp01(coverage))), 1, MaxPostSacs);
        }

        public static float Dress(MeshBuilder mesh, SeededRandom random, ClimbSpot spot, Vector3 origin, float coverage, int living, int dead, int black)
        {
            var foot = spot.Foot - origin;
            switch (spot.Kind)
            {
                case ClimbSpot.WallKind:
                    return Wall(mesh, random, spot, foot, coverage, living, dead, black);
                case ClimbSpot.PostKind:
                    return Post(mesh, random, spot, foot, coverage, living, dead, black);
                default:
                    return Bed(mesh, random, spot, foot, coverage, living, dead, black);
            }
        }

        private static float Wall(MeshBuilder mesh, SeededRandom random, ClimbSpot spot, Vector3 foot, float coverage, int living, int dead, int black)
        {
            var normal = spot.Facing;
            normal.y = 0f;
            normal.Normalize();
            var along = new Vector3(-normal.z, 0f, normal.x);
            var height = Reach(spot.Height, coverage);
            var deadShare = Mathf.Lerp(0.3f, 0.08f, coverage);
            BlightShapes.Sheet(mesh, random, foot, normal, spot.Width, height, random.Range(0, 100000), living, dead, black, deadShare, -1);
            var vines = Mathf.Clamp(Mathf.RoundToInt(coverage * spot.Width / 1.3f + random.Range(-0.3f, 0.5f)), 0, 2);
            mesh.Submesh(black);
            var top = height;
            for (var v = 0; v < vines; v++)
            {
                var start = foot + along * (random.Range(-0.45f, 0.45f) * spot.Width);
                var climb = spot.Height * random.Range(0.7f, 0.98f);
                BlightShapes.Vine(mesh, random, start, normal, along, climb, random.Range(0.035f, 0.06f));
                top = Mathf.Max(top, climb);
            }
            if (random.Value() < coverage * 0.65f)
            {
                var mound = foot + normal * random.Range(0.25f, 0.45f) + along * (random.Range(-0.35f, 0.35f) * spot.Width);
                var size = random.Range(0.26f, 0.42f) * Mathf.Lerp(0.8f, 1.2f, coverage);
                top = Mathf.Max(top, BlightShapes.Cluster(mesh, mound, size, random.Range(0, 100000), 0, living, dead, black, deadShare, 0));
            }
            mesh.Submesh(living);
            return top;
        }

        private static float Post(MeshBuilder mesh, SeededRandom random, ClimbSpot spot, Vector3 foot, float coverage, int living, int dead, int black)
        {
            var radius = spot.Width;
            var height = Reach(spot.Height, coverage);
            var deadShare = Mathf.Lerp(0.3f, 0.08f, coverage);
            mesh.Submesh(living);
            var sleeve = BlightShapes.Sleeve(mesh, random, foot, radius, height, random.Range(0, 100000), 0, out var girth);
            var top = sleeve;
            var sacs = SacCount(sleeve, coverage);
            for (var s = 0; s < sacs; s++)
            {
                var h01 = (s + random.Range(0.1f, 0.9f)) / sacs * 0.8f;
                if (random.Value() > BlightBuds.Climb(h01, random.Value()))
                {
                    continue;
                }
                var bud = random.Range(0.15f, 0.24f) * (1f - 0.35f * h01) * Mathf.Max(1f, radius * 2.5f);
                var angle = random.Range(0f, Tau);
                var rise = h01 * sleeve + bud * 0.3f;
                var ring = BlightShapes.SpiralRing(radius, 0f, girth, sleeve, rise) + bud * 0.35f;
                var center = foot + new Vector3(Mathf.Cos(angle) * ring, rise, Mathf.Sin(angle) * ring);
                var radii = new Vector3(bud, bud * random.Range(0.8f, 1.05f), bud);
                BlightShapes.BoundSac(mesh, random, center, radii, -rise, random.Range(0, 100000), PickSkin(random, living, dead, black, deadShare), black, 2, 2);
                top = Mathf.Max(top, rise + bud);
            }
            mesh.Submesh(black);
            var vines = coverage > 0.45f ? 5 : 3;
            for (var v = 0; v < vines; v++)
            {
                var climb = spot.Height * random.Range(0.5f, 0.95f);
                BlightShapes.Spiral(mesh, random, foot, radius, climb, random.Range(0.014f, 0.022f) * Mathf.Max(1f, radius * 2f), girth, sleeve);
                top = Mathf.Max(top, climb);
            }
            var size = Mathf.Max(0.32f, radius * 1.3f) * Mathf.Lerp(0.85f, 1.15f, coverage);
            top = Mathf.Max(top, BlightShapes.Cluster(mesh, foot, size, random.Range(0, 100000), 0, living, dead, black, deadShare, 0));
            mesh.Submesh(living);
            return top;
        }

        private static float Bed(MeshBuilder mesh, SeededRandom random, ClimbSpot spot, Vector3 foot, float coverage, int living, int dead, int black)
        {
            var along = spot.Facing;
            along.y = 0f;
            along.Normalize();
            var side = new Vector3(-along.z, 0f, along.x);
            var deadShare = Mathf.Lerp(0.3f, 0.08f, coverage);
            var center = foot + along * 0.3f;
            var bed = spot.Height * 0.75f;
            var top = BlightShapes.Cluster(mesh, center + Vector3.up * bed + along * random.Range(-0.4f, 0.4f), random.Range(0.42f, 0.58f), random.Range(0, 100000), 0, living, dead, black, deadShare, 0) + bed;
            var height = Reach(spot.Height, coverage);
            BlightShapes.Sheet(mesh, random, center + side * 0.72f, side, spot.Width * 0.85f, height, random.Range(0, 100000), living, dead, black, deadShare, -1);
            BlightShapes.Sheet(mesh, random, center - side * 0.72f, -side, spot.Width * 0.85f, height, random.Range(0, 100000), living, dead, black, deadShare, -1);
            mesh.Submesh(black);
            for (var c = 0; c < 2; c++)
            {
                var from = center + side * (c == 0 ? 0.75f : -0.75f) + along * random.Range(-1f, 1f);
                var to = center + Vector3.up * (bed + 0.1f) + along * random.Range(-0.8f, 0.8f);
                BlightShapes.Cord(mesh, random, from, to, random.Range(0.04f, 0.065f), -0.08f, 6);
            }
            mesh.Submesh(living);
            return Mathf.Max(top, height);
        }

        private static int PickSkin(SeededRandom random, int living, int dead, int black, float deadShare)
        {
            var roll = random.Value();
            if (roll < deadShare)
            {
                return dead;
            }
            return roll < deadShare + 0.25f ? black : living;
        }
    }
}
