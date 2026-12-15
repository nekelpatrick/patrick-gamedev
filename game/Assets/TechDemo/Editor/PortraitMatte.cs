using UnityEngine;

namespace TechDemo.Editor
{
    public static class PortraitMatte
    {
        private const float Clear = 0.002f;

        public static Color32 Combine(Color32 onBlack, Color32 onWhite)
        {
            var r = Linear(onBlack.r);
            var g = Linear(onBlack.g);
            var b = Linear(onBlack.b);
            var spread = (Linear(onWhite.r) - r + Linear(onWhite.g) - g + Linear(onWhite.b) - b) / 3f;
            var cover = Mathf.Clamp01(1f - spread);
            if (cover <= Clear)
            {
                return new Color32(0, 0, 0, 0);
            }
            return new Color32(Gamma(r / cover), Gamma(g / cover), Gamma(b / cover), (byte)Mathf.RoundToInt(cover * 255f));
        }

        private static float Linear(byte value)
        {
            return Mathf.GammaToLinearSpace(value / 255f);
        }

        private static byte Gamma(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Clamp01(value)) * 255f);
        }
    }
}
