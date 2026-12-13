using UnityEngine;

namespace TechDemo
{
    public static class WanderLeash
    {
        public static bool MayChase(Vector2 position, Vector2 home, float homeLeash)
        {
            return (position - home).sqrMagnitude <= homeLeash * homeLeash;
        }

        public static bool KeepsTarget(Vector2 position, Vector2 home, Vector2 target, float chaseLeash, float homeLeash)
        {
            return MayChase(position, home, homeLeash) && (target - position).sqrMagnitude <= chaseLeash * chaseLeash;
        }
    }
}
