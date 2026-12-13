using UnityEngine;

namespace PatrickGamedev.Core.Rendering
{
    public readonly struct OccluderFadeCone
    {
        public const float MinFocusDistance = 0.5f;
        public const float OnThreshold = 0.001f;

        private const float FlatEdge = 0.0001f;

        public OccluderFadeCone(float radius, float keep, float inner, float margin)
        {
            Radius = Mathf.Max(0f, Finite(radius));
            Keep = Mathf.Clamp01(Finite(keep));
            Inner = Mathf.Clamp01(Finite(inner));
            Margin = Mathf.Max(0f, Finite(margin));
        }

        public float Radius { get; }

        public float Keep { get; }

        public float Inner { get; }

        public float Margin { get; }

        public Vector4 Shape => new Vector4(1f, 1f - Keep, Inner, Margin);

        public Vector4 Focus(Vector3 target)
        {
            return new Vector4(target.x, target.y, target.z, Radius);
        }

        public float Discard(Vector3 eye, Vector3 target, Vector3 point)
        {
            return Discard(eye, Focus(target), Shape, point);
        }

        public static float Discard(Vector3 eye, Vector4 focus, Vector4 shape, Vector3 point)
        {
            return Mathf.Clamp01(Amount(eye, focus, shape, point) * shape.y);
        }

        public static float Amount(Vector3 eye, Vector4 focus, Vector4 shape, Vector3 point)
        {
            if (!(shape.x > OnThreshold))
            {
                return 0f;
            }
            var toFocus = new Vector3(focus.x - eye.x, focus.y - eye.y, focus.z - eye.z);
            var focusDistance = toFocus.magnitude;
            if (!(focusDistance >= MinFocusDistance))
            {
                return 0f;
            }
            var axis = toFocus / focusDistance;
            var offset = point - eye;
            var along = Vector3.Dot(offset, axis);
            if (!(along >= 0f))
            {
                return 0f;
            }
            var aside = (offset - axis * along).magnitude;
            var radius = focus.w * Mathf.Clamp01(along / focusDistance);
            var inside = 1f - Step(radius * shape.z, radius, aside);
            var front = 1f - Step(focusDistance - shape.w * 2f, focusDistance - shape.w, along);
            return inside * front * shape.x;
        }

        public static float Step(float edge0, float edge1, float x)
        {
            if (!(edge1 - edge0 > FlatEdge))
            {
                return x >= edge1 ? 1f : 0f;
            }
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Finite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }
    }
}
