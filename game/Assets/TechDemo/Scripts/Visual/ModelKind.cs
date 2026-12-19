using UnityEngine;

namespace TechDemo
{
    public sealed class ModelKind
    {
        public const int IdleSlot = 0;
        public const int WalkSlot = 1;
        public const int RunSlot = 2;
        public const int AttackSlot = 3;
        public const int HitSlot = 4;
        public const int SlotCount = 5;
        public const int FlinchOverlay = 0;
        public const int OverlayCount = 1;

        public ModelKind(UnitKind kind, GameObject prefab)
        {
            Kind = kind;
            Prefab = prefab;
            Clips = new AnimationClip[SlotCount];
            Overlays = new AnimationClip[OverlayCount];
        }

        public UnitKind Kind { get; }

        public GameObject Prefab { get; }

        public AnimationClip[] Clips { get; }

        public AnimationClip[] Overlays { get; }

        public float Scale { get; set; } = 1f;

        public float Height { get; set; } = 1.8f;

        public float WalkSpeed { get; set; } = 1.5f;

        public float RunSpeed { get; set; } = 4f;

        public float RunStart { get; set; } = 2.5f;

        public float WalkRateMax { get; set; } = 1.8f;

        public float RunRateMin { get; set; } = 0.7f;

        public bool DarkFlash { get; set; }

        public bool Eyes { get; set; }

        public float RunRateMax { get; set; } = 1.6f;

        public bool Lurch { get; set; }

        public ModelProp Prop { get; set; }

        public ModelProp ArmProp { get; set; }

        public Pose? HandFit { get; set; }

        public Pose? ArmFit { get; set; }

        public float AimYaw { get; set; }

        public float AimTime { get; set; } = -1f;

        public float HitTime { get; set; } = -1f;

        public float Mass { get; set; } = 75f;

        public bool Rust { get; set; }

        public ModelTone Tone { get; set; }

        public bool Shamble { get; set; }

        public bool Human { get; set; }

        public bool Measured { get; set; }

        public ModelPose[] LiePoses { get; set; } = System.Array.Empty<ModelPose>();

        public ModelPose LiePose(int seed)
        {
            int count = LiePoses.Length;
            return count > 0 ? LiePoses[(seed % count + count) % count] : null;
        }

        public AnimationClip Clip(int slot)
        {
            return slot >= 0 && slot < SlotCount ? Clips[slot] : null;
        }
    }
}
