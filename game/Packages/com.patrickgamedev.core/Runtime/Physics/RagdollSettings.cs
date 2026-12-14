using UnityEngine;

namespace PatrickGamedev.Core
{
    public readonly struct RagdollSettings
    {
        public readonly float TotalMass;
        public readonly PhysicsMaterial Material;
        public readonly int Layer;
        public readonly bool Interpolate;
        public readonly float MaxDepenetration;
        public readonly float LinearDamping;
        public readonly float AngularDamping;

        public RagdollSettings(float totalMass, PhysicsMaterial material, int layer, bool interpolate, float maxDepenetration, float linearDamping, float angularDamping)
        {
            TotalMass = totalMass > 0.1f ? totalMass : 0.1f;
            Material = material;
            Layer = layer < 0 ? 0 : (layer > 31 ? 31 : layer);
            Interpolate = interpolate;
            MaxDepenetration = maxDepenetration > 0f ? maxDepenetration : 1f;
            LinearDamping = linearDamping > 0f ? linearDamping : 0f;
            AngularDamping = angularDamping > 0f ? angularDamping : 0f;
        }

        public static RagdollSettings Default => new RagdollSettings(70f, null, 0, true, 3f, 0.05f, 0.4f);

        public RagdollSettings WithMass(float totalMass)
        {
            return new RagdollSettings(totalMass, Material, Layer, Interpolate, MaxDepenetration, LinearDamping, AngularDamping);
        }

        public RagdollSettings WithMaterial(PhysicsMaterial material, int layer)
        {
            return new RagdollSettings(TotalMass, material, layer, Interpolate, MaxDepenetration, LinearDamping, AngularDamping);
        }
    }
}
