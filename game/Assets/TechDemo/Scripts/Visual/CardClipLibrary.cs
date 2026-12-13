using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class CardClipLibrary
    {
        public const string IdleName = "idle";
        public const string WalkName = "walk";
        public const string AttackName = "attack";

        private static readonly Dictionary<string, CardClip> Cache = new Dictionary<string, CardClip>(48);

        public static CardClip Load(UnitKind kind, string name)
        {
            string path = DemoPaths.AnimClip(kind, name);
            if (Cache.TryGetValue(path, out var cached) && (cached == null || cached.Atlas != null))
            {
                return cached;
            }
            var clip = Read(path);
            Cache[path] = clip;
            return clip;
        }

        private static CardClip Read(string path)
        {
            var atlas = Resources.Load<Texture2D>(path);
            if (atlas == null)
            {
                return null;
            }
            var meta = Resources.Load<TextAsset>(path);
            if (meta == null)
            {
                Debug.LogWarning("CardClipLibrary: " + path + " has an atlas but no json, the card stays still.");
                return null;
            }
            if (!CardClip.TryParse(meta.text, atlas, out var clip))
            {
                Debug.LogWarning("CardClipLibrary: could not read the json of " + path + ", the card stays still.");
                return null;
            }
            return clip;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            Cache.Clear();
        }
    }
}
