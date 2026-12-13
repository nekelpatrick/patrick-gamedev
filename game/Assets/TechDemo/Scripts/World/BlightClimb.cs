using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class BlightClimb
    {
        public const float MinCoverage = 0.12f;
        public const float NearReach = 6f;
        public const float FarReach = 30f;
        private const float Tau = Mathf.PI * 2f;
        private const float RingStep = 0.26f;
        private const float BudSpacing = 0.34f;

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
                top = Mathf.Max(top, BlightShapes.Cluster(mesh, random, mound, size, random.Range(0, 100000), 0, living, dead, black, deadShare, 0));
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
            var top = BlightShapes.Sleeve(mesh, random, foot, radius, height, random.Range(0, 100000), 0);
            for (var h = 0.12f; h < top; h += RingStep)
            {
                var h01 = h / Mathf.Max(top, 0.01f);
                var girth = Tau * (radius + 0.16f);
                var count = Mathf.Clamp(Mathf.RoundToInt(girth / BudSpacing), 3, 22);
                var spin = random.Range(0f, Tau);
                for (var k = 0; k < count; k++)
                {
                    if (random.Value() > BlightBuds.Climb(h01, random.Value()))
                    {
                        continue;
                    }
                    var bud = random.Range(0.13f, 0.22f) * (1f - 0.4f * h01);
                    var angle = spin + (k + random.Range(-0.3f, 0.3f)) * Tau / count;
                    var ring = radius + 0.1f + bud * 0.35f;
                    var center = foot + new Vector3(Mathf.Cos(angle) * ring, h + random.Range(-0.06f, 0.06f), Mathf.Sin(angle) * ring);
                    mesh.Submesh(PickSkin(random, living, dead, black, deadShare));
                    BlightShapes.Nodule(mesh, center, new Vector3(bud, bud * random.Range(0.8f, 1.1f), bud), random.Range(0, 100000), 0.22f, 0.1f, -1);
                    top = Mathf.Max(top, center.y - foot.y + bud);
                }
            }
            mesh.Submesh(black);
            var vines = coverage > 0.45f ? 2 : 1;
            for (var v = 0; v < vines; v++)
            {
                var climb = spot.Height * random.Range(0.6f, 0.95f);
                BlightShapes.Spiral(mesh, random, foot, radius, climb, random.Range(0.035f, 0.055f) * Mathf.Max(1f, radius * 2f));
                top = Mathf.Max(top, climb);
            }
            var size = Mathf.Max(0.32f, radius * 1.3f) * Mathf.Lerp(0.85f, 1.15f, coverage);
            top = Mathf.Max(top, BlightShapes.Cluster(mesh, random, foot, size, random.Range(0, 100000), 0, living, dead, black, deadShare, 0));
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
            var top = BlightShapes.Cluster(mesh, random, center + Vector3.up * bed + along * random.Range(-0.4f, 0.4f), random.Range(0.42f, 0.58f), random.Range(0, 100000), 0, living, dead, black, deadShare, 0) + bed;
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
