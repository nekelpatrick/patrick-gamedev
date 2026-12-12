namespace TechDemo.Editor
{
    public readonly struct RenderShotStats
    {
        public RenderShotStats(double mean, double bottom, double top, double clipped)
        {
            Mean = mean;
            Bottom = bottom;
            Top = top;
            Clipped = clipped;
        }

        public double Mean { get; }

        public double Bottom { get; }

        public double Top { get; }

        public double Clipped { get; }
    }
}
