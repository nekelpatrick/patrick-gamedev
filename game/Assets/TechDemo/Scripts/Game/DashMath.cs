using UnityEngine;

namespace TechDemo
{
    public static class DashMath
    {
        public static float Step(float distanceLeft, float speed, float deltaTime)
        {
            if (!(distanceLeft > 0f) || !(speed > 0f) || !(deltaTime > 0f))
            {
                return 0f;
            }
            return Mathf.Min(distanceLeft, speed * deltaTime);
        }
    }
}
