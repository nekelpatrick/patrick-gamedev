namespace PatrickGamedev.Core
{
    public readonly struct RagdollLimit
    {
        public readonly RagdollAxis TwistAxis;
        public readonly RagdollAxis SwingAxis;
        public readonly float LowTwist;
        public readonly float HighTwist;
        public readonly float Swing1;
        public readonly float Swing2;
        public readonly float RadiusShare;

        public RagdollLimit(RagdollAxis twistAxis, RagdollAxis swingAxis, float lowTwist, float highTwist, float swing1, float swing2, float radiusShare)
        {
            TwistAxis = twistAxis;
            SwingAxis = swingAxis;
            LowTwist = lowTwist;
            HighTwist = highTwist;
            Swing1 = swing1;
            Swing2 = swing2;
            RadiusShare = radiusShare;
        }
    }
}
