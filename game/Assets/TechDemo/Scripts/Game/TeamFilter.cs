using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal struct TeamFilter : ISpatialFilter
    {
        public Unit[] Units;
        public Team Team;
        public Vector2 Leash;
        public float LeashSqr;
        public bool GroundOnly;

        public bool Accept(int index, Vector2 position)
        {
            var unit = Units[index];
            if (unit == null || !unit.Alive || unit.Asleep || unit.Team != Team)
            {
                return false;
            }
            if (GroundOnly && unit.Airborne)
            {
                return false;
            }
            return LeashSqr <= 0f || (position - Leash).sqrMagnitude <= LeashSqr;
        }
    }
}
