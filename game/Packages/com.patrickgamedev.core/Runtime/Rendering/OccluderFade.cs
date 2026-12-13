using UnityEngine;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core.Rendering
{
    public static class OccluderFade
    {
        public const string ShaderName = "PatrickGamedev/OccluderFade";
        public const string ForwardLightMode = "UniversalForwardOnly";
        public const string DepthNormalsLightMode = "DepthNormalsOnly";

        public static readonly int FocusId = Shader.PropertyToID("_OccluderFadeFocus");
        public static readonly int ShapeId = Shader.PropertyToID("_OccluderFadeShape");

        private static readonly ShaderTagId LightModeTag = new ShaderTagId("LightMode");
        private static readonly ShaderTagId ForwardOnlyTag = new ShaderTagId(ForwardLightMode);
        private static readonly ShaderTagId ForwardTag = new ShaderTagId("UniversalForward");

        public static bool IsOn => Shader.GetGlobalVector(ShapeId).x > OccluderFadeCone.OnThreshold;

        public static bool IsReady(Shader shader)
        {
            if (shader == null || !shader.isSupported)
            {
                return false;
            }
            var subshaders = shader.subshaderCount;
            for (var s = 0; s < subshaders; s++)
            {
                var passes = shader.GetPassCountInSubshader(s);
                for (var p = 0; p < passes; p++)
                {
                    var lightMode = shader.FindPassTagValue(s, p, LightModeTag);
                    if (lightMode == ForwardOnlyTag || lightMode == ForwardTag)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static void Feed(Vector3 target, OccluderFadeCone cone)
        {
            if (!Finite(target.x) || !Finite(target.y) || !Finite(target.z))
            {
                Clear();
                return;
            }
            Shader.SetGlobalVector(FocusId, cone.Focus(target));
            Shader.SetGlobalVector(ShapeId, cone.Shape);
        }

        public static void Clear()
        {
            Shader.SetGlobalVector(ShapeId, Vector4.zero);
        }

        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
