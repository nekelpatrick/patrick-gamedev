using System;
using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    public static class ModelLibrary
    {
        public const string CardsFlag = "-cards";
        public const string Characters = "TechDemo/Models/Characters/";
        public const string Anim = "TechDemo/Models/Anim/";
        public const string Props = "TechDemo/Models/Props/";
        public const string IdleClip = "idle";
        public const string WalkClip = "walk";
        public const string RunClip = "run";
        public const string ShambleClip = "shamble";
        public const string SwordClip = "attack_sword";
        public const string ShootClip = "attack_shoot";
        public const string ClawClip = "attack_claw";
        public const string HitClip = "hit";
        private const string PreviewPrefix = "__preview__";

        private static readonly GameObject[] StandIns = new GameObject[CardFactory.KindCount];
        private static readonly AnimationClip[][] StandInClips = new AnimationClip[CardFactory.KindCount][];

        public static bool Enabled { get; set; } = true;

        public static string Name(UnitKind kind)
        {
            return DemoPaths.CharacterTexture(kind).Substring(DemoPaths.Characters.Length);
        }

        public static string ModelPath(UnitKind kind)
        {
            return Characters + Name(kind);
        }

        public static string ClipPath(string clipName)
        {
            return Anim + clipName;
        }

        public static string KindClipPath(UnitKind kind, string clipName)
        {
            return Anim + Name(kind) + "_" + clipName;
        }

        public static string AttackClip(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Crossbowman:
                    return ShootClip;
                case UnitKind.Wolf:
                case UnitKind.Enferrujado:
                case UnitKind.CaoDeFerro:
                case UnitKind.Fundidor:
                case UnitKind.Faminto:
                    return ClawClip;
                default:
                    return SwordClip;
            }
        }

        public static GameObject LoadModel(UnitKind kind)
        {
            int index = (int)kind;
            if (index >= 0 && index < StandIns.Length && StandIns[index] != null)
            {
                return StandIns[index];
            }
            return Resources.Load<GameObject>(ModelPath(kind));
        }

        public static string PropName(ModelProp prop)
        {
            switch (prop)
            {
                case ModelProp.Spear:
                    return "spear";
                case ModelProp.Crossbow:
                    return "crossbow";
                case ModelProp.Shield:
                    return "shield";
                case ModelProp.Pitchfork:
                    return "pitchfork";
                case ModelProp.Ladle:
                    return "ladle";
                case ModelProp.Maul:
                    return "maul";
                case ModelProp.Bucket:
                    return "bucket";
                case ModelProp.Firewood:
                    return "firewood";
                default:
                    return null;
            }
        }

        public static GameObject LoadProp(ModelProp prop)
        {
            var name = PropName(prop);
            return name != null ? Resources.Load<GameObject>(Props + name) : null;
        }

        public static AnimationClip LoadClip(UnitKind kind, string clipName)
        {
            int index = (int)kind;
            if (index >= 0 && index < StandInClips.Length && StandInClips[index] != null)
            {
                return Find(StandInClips[index], clipName, false);
            }
            var own = Find(Resources.LoadAll<AnimationClip>(KindClipPath(kind, clipName)), Name(kind) + "_" + clipName, true);
            if (own != null)
            {
                return own;
            }
            return Find(Resources.LoadAll<AnimationClip>(ClipPath(clipName)), clipName, true);
        }

        internal static void SetStandIn(UnitKind kind, GameObject prefab, AnimationClip[] clips)
        {
            int index = (int)kind;
            if (index < 0 || index >= StandIns.Length)
            {
                return;
            }
            StandIns[index] = prefab;
            StandInClips[index] = prefab != null ? clips ?? Array.Empty<AnimationClip>() : null;
        }

        internal static void ClearStandIns()
        {
            for (int i = 0; i < StandIns.Length; i++)
            {
                StandIns[i] = null;
                StandInClips[i] = null;
            }
        }

        private static AnimationClip Find(AnimationClip[] clips, string clipName, bool anyNamed)
        {
            if (clips == null || clips.Length == 0)
            {
                return null;
            }
            AnimationClip fallback = null;
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                if (clip == null)
                {
                    continue;
                }
                if (string.Equals(clip.name, clipName, StringComparison.Ordinal))
                {
                    return clip;
                }
                if (anyNamed && fallback == null && !clip.name.StartsWith(PreviewPrefix, StringComparison.Ordinal))
                {
                    fallback = clip;
                }
            }
            return fallback;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Enabled = !CommandLine.Has(CardsFlag);
            ClearStandIns();
        }
    }
}
