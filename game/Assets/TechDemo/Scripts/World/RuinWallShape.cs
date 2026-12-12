namespace TechDemo
{
    public struct RuinWallShape
    {
        public float Width;
        public float Thickness;
        public float Base;
        public float Height;
        public float Gable;
        public float Slope;
        public float Roughness;
        public float Course;
        public float ColumnWidth;
        public float NotchCenter;
        public float NotchWidth;
        public float NotchDepth;
        public float OpeningWidth;
        public float OpeningCenter;
        public float OpeningSpring;
        public float OpeningRadius;
        public int Seed;

        public static RuinWallShape Plain(float width, float thickness, float height, float roughness, int seed)
        {
            var shape = new RuinWallShape();
            shape.Width = width;
            shape.Thickness = thickness;
            shape.Height = height;
            shape.Roughness = roughness;
            shape.Course = 0.3f;
            shape.ColumnWidth = 0.55f;
            shape.OpeningRadius = 1f;
            shape.Seed = seed;
            return shape;
        }

        public RuinWallShape WithArch(float width, float spring, float radius, float center)
        {
            var shape = this;
            shape.OpeningWidth = width;
            shape.OpeningSpring = spring;
            shape.OpeningRadius = radius;
            shape.OpeningCenter = center;
            return shape;
        }

        public RuinWallShape WithNotch(float center, float width, float depth)
        {
            var shape = this;
            shape.NotchCenter = center;
            shape.NotchWidth = width;
            shape.NotchDepth = depth;
            return shape;
        }
    }
}
