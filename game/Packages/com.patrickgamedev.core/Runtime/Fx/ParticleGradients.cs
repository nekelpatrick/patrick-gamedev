using UnityEngine;

namespace PatrickGamedev.Core
{
    public static class ParticleGradients
    {
        public static Gradient Fade(Color color, float fadeIn, float holdUntil)
        {
            return Build(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.001f, fadeIn)), new GradientAlphaKey(1f, Mathf.Max(fadeIn + 0.001f, holdUntil)), new GradientAlphaKey(0f, 1f) });
        }

        public static Gradient Cool(Color start, Color middle, Color end, float holdUntil)
        {
            return Build(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, 0.35f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, Mathf.Clamp(holdUntil, 0.01f, 0.99f)), new GradientAlphaKey(0f, 1f) });
        }

        public static Gradient Fire(Color hot, Color middle, Color cool, float fadeIn)
        {
            return Build(
                new[] { new GradientColorKey(hot, 0f), new GradientColorKey(middle, 0.3f), new GradientColorKey(cool, 0.75f), new GradientColorKey(cool, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.01f, fadeIn)), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        }

        public static Gradient Blink(Color color)
        {
            return Build(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.15f, 0.27f), new GradientAlphaKey(0.9f, 0.42f),
                    new GradientAlphaKey(0.1f, 0.58f), new GradientAlphaKey(1f, 0.74f), new GradientAlphaKey(0.2f, 0.88f), new GradientAlphaKey(0f, 1f)
                });
        }

        public static Gradient Flare(Color start, Color middle, Color end, float fadeIn, float middleTime, float peak)
        {
            return Build(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, middleTime), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, fadeIn), new GradientAlphaKey(peak * 0.7f, 0.65f), new GradientAlphaKey(0f, 1f) });
        }

        public static Gradient Puff(Color start, Color end)
        {
            return Build(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        }

        private static Gradient Build(GradientColorKey[] colors, GradientAlphaKey[] alphas)
        {
            var gradient = new Gradient();
            gradient.SetKeys(colors, alphas);
            return gradient;
        }
    }
}
