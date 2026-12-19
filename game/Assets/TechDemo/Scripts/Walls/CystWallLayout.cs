using UnityEngine;

namespace TechDemo
{
    public static class CystWallLayout
    {
        public const int MaxCysts = 2;
        public const float CystSpacing = 5.4f;
        public const float CystBehind = 0.6f;
        public const float CystRadius = 1.25f;
        public const float CystHeight = 2.6f;
        public const float SacRow = 1.7f;

        public static int CystCount(int wall)
        {
            return wall >= WorldLayout.WallCount - 1 && WorldLayout.WallCount > 1 ? 2 : 1;
        }

        private static float[] _laneX;

        public static float LaneX(int wall)
        {
            if (_laneX == null)
            {
                var lanes = new float[WorldLayout.WallCount];
                for (var w = 0; w < lanes.Length; w++)
                {
                    var stops = RootLanes.MainStops(w);
                    lanes[w] = stops[stops.Length - 1].x;
                }
                _laneX = lanes;
            }
            return _laneX[Mathf.Clamp(wall, 0, WorldLayout.WallCount - 1)];
        }

        public static Vector2 Cyst(int wall, int index)
        {
            var count = CystCount(wall);
            var share = count > 1 ? index - (count - 1) * 0.5f : 0f;
            return new Vector2(LaneX(wall) + share * CystSpacing, WorldLayout.WallZ(wall) + CystBehind);
        }

        public static Vector2 Sac(int wall, int index)
        {
            var side = (index & 1) == 0 ? -1f : 1f;
            var step = index / 2;
            var count = CystCount(wall);
            var reach = (count - 1) * CystSpacing * 0.5f + 3.2f + step * 2.6f;
            return new Vector2(LaneX(wall) + side * reach, WorldLayout.WallZ(wall) - SacRow);
        }

        public static Vector2 Hold(int wall, int cyst, int slot, float depth, float spacing, float rowGap)
        {
            var center = Cyst(wall, cyst);
            var row = slot < 5 ? 0 : 1;
            var k = row == 0 ? slot : slot - 5;
            var side = (k & 1) == 0 ? 1f : -1f;
            var x = row == 0 ? side * ((k + 1) / 2) * spacing : side * (k / 2 + 0.5f) * spacing;
            return new Vector2(center.x + x, WorldLayout.WallZ(wall) - depth - row * rowGap);
        }
    }
}
