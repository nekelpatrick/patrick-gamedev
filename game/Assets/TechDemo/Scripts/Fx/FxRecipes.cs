using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal static class FxRecipes
    {
        public const float CleanseRadius = 4f;
        public const float LevelUpEmberLife = 0.38f;
        public const float LevelUpCoreHeight = 0.15f;
        private const float CleanseStart = 0.6f;
        private const float CleanseDrag = 4f;
        private const float CleanseLife = 0.75f;
        private const float RingPeak = 0.82f;

        public static FxPool HitSpark(Transform parent, FxMaterials m, Transform ground, SeededRandom random, bool night)
        {
            var tones = HitTones.For(night);
            var root = FxParticles.Root(parent, night ? "HitSpark Night" : "HitSpark");
            var sparks = FxParticles.Layer(root, "Sparks", m.Get(FxMaterialKind.Spark, 6f), 96, 0.5f);
            FxParticles.Start(sparks, 0.16f, 0.4f, 7f, 16f, 0.05f, 0.1f);
            FxParticles.Tint(sparks, tones.SparkHot, tones.SparkCool);
            FxParticles.Cone(sparks, 38f, 0.05f, Vector3.zero, Vector3.zero);
            FxParticles.Gravity(sparks, 1.6f);
            FxParticles.Drag(sparks, 3f);
            FxParticles.Collide(sparks, ground, 0.35f, 0.4f, 0.25f);
            FxParticles.Stretch(sparks, 0.035f, 1.2f);
            FxParticles.Colors(sparks, FxParticles.Cool(Color.white, tones.SparkMiddle, tones.SparkEnd, 0.55f));
            FxParticles.Sort(sparks, -20f);

            var flash = FxParticles.Layer(root, "Flash", m.Get(FxMaterialKind.Additive, 4f), 8, 0.2f);
            FxParticles.Start(flash, 0.07f, 0.09f, 0f, 0f, 0.7f, 0.9f);
            FxParticles.Tint(flash, tones.FlashHot, tones.FlashCool);
            FxParticles.Sphere(flash, 0.01f, Vector3.zero);
            FxParticles.Grow(flash, 1f, 0.35f);
            FxParticles.Colors(flash, FxParticles.Fade(Color.white, 0f, 0.3f));
            FxParticles.Sort(flash, -30f);

            var motes = FxParticles.Layer(root, "Motes", m.Get(FxMaterialKind.Ember, 4f), 32, 0.5f);
            FxParticles.Start(motes, 0.4f, 0.8f, 1f, 3.5f, 0.03f, 0.06f);
            FxParticles.Tint(motes, tones.MoteHot, tones.MoteCool);
            FxParticles.Cone(motes, 60f, 0.1f, Vector3.zero, Vector3.zero);
            FxParticles.Gravity(motes, -0.1f);
            FxParticles.Drag(motes, 2.5f);
            FxParticles.Noise(motes, 0.6f, 1.5f);
            FxParticles.Colors(motes, FxParticles.Cool(Color.white, tones.MoteMiddle, tones.MoteEnd, 0.4f));
            return new FxPool(root, new[] { 16, 1, 6 }, new bool[3], 16, FxOrient.Full, 1f, true, random);
        }

        public static FxPool Blood(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "Blood");
            var drops = FxParticles.Layer(root, "Drops", m.Get(FxMaterialKind.Alpha), 96, 0.8f);
            FxParticles.Start(drops, 0.45f, 0.85f, 2.5f, 6f, 0.05f, 0.11f);
            FxParticles.Tint(drops, FxPalette.Blood, FxPalette.BloodDark);
            FxParticles.Cone(drops, 32f, 0.06f, Vector3.zero, new Vector3(-22f, 0f, 0f));
            FxParticles.Gravity(drops, 2.2f);
            FxParticles.Stretch(drops, 0.04f, 1.3f);
            FxParticles.Collide(drops, ground, 0f, 1f, 1f);
            FxParticles.Colors(drops, FxParticles.Fade(Color.white, 0f, 0.85f));
            FxParticles.Sort(drops, -5f);

            var splats = FxParticles.Layer(drops.transform, "Splats", m.Get(FxMaterialKind.Splat), 128, 1f);
            FxParticles.Start(splats, 4f, 6f, 0f, 0f, 0.14f, 0.36f);
            FxParticles.Tint(splats, new Color(0.24f, 0.015f, 0.01f, 0.92f), new Color(0.15f, 0.01f, 0.01f, 0.88f));
            FxParticles.Spin(splats, 0f);
            FxParticles.Flat(splats);
            FxParticles.Burst(splats, 1);
            FxParticles.Sphere(splats, 0.0001f, new Vector3(0f, 0.02f, 0f));
            FxParticles.Pop(splats, 0.55f, 0.06f, 1f);
            FxParticles.Colors(splats, FxParticles.Fade(Color.white, 0f, 0.75f));
            FxParticles.Sort(splats, 80f);
            FxParticles.SubOnCollision(drops, splats);

            var mist = FxParticles.Layer(root, "Mist", m.Get(FxMaterialKind.Smoke), 8, 0.5f);
            FxParticles.Start(mist, 0.25f, 0.4f, 0.5f, 1.5f, 0.3f, 0.5f);
            FxParticles.Tint(mist, new Color(0.28f, 0.02f, 0.02f, 0.45f), new Color(0.18f, 0.01f, 0.01f, 0.35f));
            FxParticles.Cone(mist, 25f, 0.05f, Vector3.zero, Vector3.zero);
            FxParticles.Grow(mist, 0.6f, 1.4f);
            FxParticles.Spin(mist, 1f);
            FxParticles.Colors(mist, FxParticles.Fade(Color.white, 0f, 0.3f));
            return new FxPool(root, new[] { 14, 2 }, new bool[2], 12, FxOrient.Full, 1f, false, random);
        }

        public static FxPool RustFlakes(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "RustFlakes");
            var flakes = FxParticles.Layer(root, "Flakes", m.Get(FxMaterialKind.Flake), 64, 1f);
            FxParticles.Start(flakes, 0.7f, 1.2f, 2f, 5.5f, 0.05f, 0.13f);
            FxParticles.Tint(flakes, FxPalette.Rust, FxPalette.Soot);
            FxParticles.Cone(flakes, 45f, 0.08f, Vector3.zero, new Vector3(-20f, 0f, 0f));
            FxParticles.Gravity(flakes, 1.6f);
            FxParticles.Drag(flakes, 1.2f);
            FxParticles.Spin(flakes, 7f);
            FxParticles.Collide(flakes, ground, 0.2f, 0.6f, 0f);
            FxParticles.Colors(flakes, FxParticles.Fade(Color.white, 0f, 0.8f));

            var ash = FxParticles.Layer(root, "Ash", m.Get(FxMaterialKind.Dust), 48, 1f);
            FxParticles.Start(ash, 0.8f, 1.6f, 0.5f, 1.8f, 0.05f, 0.12f);
            FxParticles.Tint(ash, FxPalette.AshDark, FxPalette.Ash);
            FxParticles.Cone(ash, 55f, 0.1f, Vector3.zero, Vector3.zero);
            FxParticles.Gravity(ash, -0.05f);
            FxParticles.Drag(ash, 2f);
            FxParticles.Noise(ash, 0.5f, 1.2f);
            FxParticles.Grow(ash, 0.6f, 1.6f);
            FxParticles.Colors(ash, FxParticles.Fade(Color.white, 0.1f, 0.5f));

            var glints = FxParticles.Layer(root, "Glints", m.Get(FxMaterialKind.Ember, 5f), 16, 1f);
            FxParticles.Start(glints, 0.3f, 0.6f, 1.5f, 3.5f, 0.025f, 0.05f);
            FxParticles.Tint(glints, FxPalette.Ember, FxPalette.Slag);
            FxParticles.Cone(glints, 50f, 0.05f, Vector3.zero, Vector3.zero);
            FxParticles.Gravity(glints, 0.6f);
            FxParticles.Colors(glints, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.4f));
            FxParticles.Sort(glints, -20f);
            return new FxPool(root, new[] { 12, 8, 3 }, new bool[3], 12, FxOrient.Full, 1f, true, random);
        }

        public static FxPool Dust(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "Dust");
            var puffs = FxParticles.Layer(root, "Puffs", m.Get(FxMaterialKind.Dust), 48, 1.2f);
            FxParticles.Start(puffs, 0.6f, 1.1f, 0.4f, 1.4f, 0.35f, 0.7f);
            FxParticles.Tint(puffs, FxPalette.Alpha(FxPalette.Dust, 0.55f), FxPalette.Alpha(FxPalette.DustDark, 0.45f));
            FxParticles.Ring(puffs, 0.3f, 1f, 0.15f);
            FxParticles.Velocity(puffs, new Vector3(0f, 0.1f, 0.2f), new Vector3(0f, 0.35f, 0.9f), 0f, 0f);
            FxParticles.Grow(puffs, 0.5f, 1.4f);
            FxParticles.Spin(puffs, 0.8f);
            FxParticles.Drag(puffs, 2f);
            FxParticles.Colors(puffs, FxParticles.Fade(Color.white, 0.1f, 0.35f));
            FxParticles.Sort(puffs, 20f);

            var grit = FxParticles.Layer(root, "Grit", m.Get(FxMaterialKind.Flake), 24, 0.6f);
            FxParticles.Start(grit, 0.3f, 0.55f, 1.5f, 3f, 0.025f, 0.05f);
            FxParticles.Tint(grit, FxPalette.DustDark, FxPalette.Stone);
            FxParticles.ConeUp(grit, 40f, 0.2f, 0.05f);
            FxParticles.Gravity(grit, 2.5f);
            FxParticles.Spin(grit, 8f);
            FxParticles.Collide(grit, ground, 0.3f, 0.5f, 0f);
            return new FxPool(root, new[] { 6, 4 }, new[] { true, true }, 12, FxOrient.Flat, 0f, true, random);
        }

        public static FxPool SlashMotes(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "SlashMotes");
            var motes = FxParticles.Layer(root, "Motes", m.Get(FxMaterialKind.Ember, 5f), 32, 0.5f);
            FxParticles.Start(motes, 0.25f, 0.45f, 2f, 4.5f, 0.03f, 0.06f);
            FxParticles.Tint(motes, FxPalette.GoldPale, FxPalette.Gold);
            FxParticles.Cone(motes, 55f, 0.6f, new Vector3(0f, 0f, 0.4f), Vector3.zero);
            FxParticles.Drag(motes, 3f);
            FxParticles.Gravity(motes, 0.3f);
            FxParticles.Colors(motes, FxParticles.Cool(Color.white, FxPalette.Gold, FxPalette.Ember, 0.35f));
            FxParticles.Sort(motes, -20f);
            return new FxPool(root, new[] { 5 }, new bool[1], 8, FxOrient.Full, 0.9f, true, random);
        }

        public static FxPool ClawBits(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "ClawBits");
            var bits = FxParticles.Layer(root, "Bits", m.Get(FxMaterialKind.Spark, 2.5f), 32, 0.5f);
            FxParticles.Start(bits, 0.2f, 0.4f, 3f, 6f, 0.03f, 0.05f);
            FxParticles.Tint(bits, FxPalette.Bone, FxPalette.WolfRed);
            FxParticles.Cone(bits, 45f, 0.5f, new Vector3(0f, 0f, 0.4f), Vector3.zero);
            FxParticles.Stretch(bits, 0.03f, 1f);
            FxParticles.Drag(bits, 3f);
            FxParticles.Colors(bits, FxParticles.Cool(Color.white, FxPalette.Bone, FxPalette.WolfRed, 0.4f));
            FxParticles.Sort(bits, -20f);
            return new FxPool(root, new[] { 6 }, new bool[1], 8, FxOrient.Full, 0.9f, true, random);
        }

        public static FxPool DeathBurst(Transform parent, FxMaterials m, Transform ground, SeededRandom random, bool night)
        {
            var tones = HitTones.For(night);
            var root = FxParticles.Root(parent, night ? "DeathBurst Night" : "DeathBurst");
            var chunks = FxParticles.Layer(root, "Chunks", m.Get(FxMaterialKind.Flake), 80, 1.5f);
            FxParticles.Start(chunks, 0.8f, 1.4f, 1.5f, 4.5f, 0.07f, 0.18f);
            FxParticles.Tint(chunks, FxPalette.Rust, FxPalette.Soot);
            FxParticles.Box(chunks, new Vector3(0.5f, 1.2f, 0.3f), new Vector3(0f, -0.1f, 0f));
            FxParticles.Velocity(chunks, new Vector3(0f, 0.5f, 0.8f), new Vector3(0f, 1.5f, 2f), 0f, 0f);
            FxParticles.Gravity(chunks, 2f);
            FxParticles.Spin(chunks, 8f);
            FxParticles.Collide(chunks, ground, 0.25f, 0.5f, 0f);
            FxParticles.Colors(chunks, FxParticles.Fade(Color.white, 0f, 0.8f));

            var embers = FxParticles.Layer(root, "Embers", m.Get(FxMaterialKind.Spark, 5f), 64, 1f);
            FxParticles.Start(embers, 0.4f, 0.9f, 3f, 7f, 0.03f, 0.06f);
            FxParticles.Tint(embers, tones.EmberHot, tones.EmberCool);
            FxParticles.Sphere(embers, 0.3f, Vector3.zero);
            FxParticles.Gravity(embers, 0.8f);
            FxParticles.Drag(embers, 2f);
            FxParticles.Stretch(embers, 0.03f, 1f);
            FxParticles.Colors(embers, FxParticles.Cool(Color.white, tones.EmberMiddle, tones.EmberEnd, 0.5f));
            FxParticles.Sort(embers, -20f);

            var crumble = FxParticles.Layer(root, "Crumble", m.Get(FxMaterialKind.Dust), 24, 1f);
            FxParticles.Start(crumble, 0.8f, 1.4f, 0.3f, 1f, 0.6f, 1.1f);
            FxParticles.Tint(crumble, new Color(0.42f, 0.22f, 0.13f, 0.5f), new Color(0.26f, 0.18f, 0.15f, 0.4f));
            FxParticles.Box(crumble, new Vector3(0.5f, 1f, 0.3f), new Vector3(0f, -0.2f, 0f));
            FxParticles.Grow(crumble, 0.6f, 1.6f);
            FxParticles.Spin(crumble, 0.6f);
            FxParticles.Drag(crumble, 1.5f);
            FxParticles.Colors(crumble, FxParticles.Fade(Color.white, 0.08f, 0.4f));

            var smoke = FxParticles.Layer(root, "Smoke", m.Get(FxMaterialKind.Smoke), 16, 1f);
            FxParticles.Start(smoke, 1.2f, 2f, 0.6f, 1.2f, 0.5f, 0.9f);
            FxParticles.Tint(smoke, FxPalette.Alpha(FxPalette.Soot, 0.5f), FxPalette.Alpha(FxPalette.RustDark, 0.4f));
            FxParticles.ConeUp(smoke, 20f, 0.2f, 0f);
            FxParticles.Grow(smoke, 0.7f, 2f);
            FxParticles.Spin(smoke, 0.5f);
            FxParticles.Colors(smoke, FxParticles.Fade(Color.white, 0.1f, 0.45f));
            FxParticles.Sort(smoke, 30f);

            var flash = FxParticles.Layer(root, "Flash", m.Get(FxMaterialKind.Additive, 5f), 6, 0.3f);
            FxParticles.Start(flash, 0.1f, 0.14f, 0f, 0f, 1.8f, 2.2f);
            FxParticles.Tint(flash, tones.DeathFlashHot, tones.DeathFlashCool);
            FxParticles.Sphere(flash, 0.01f, Vector3.zero);
            FxParticles.Grow(flash, 0.6f, 1f);
            FxParticles.Colors(flash, FxParticles.Fade(Color.white, 0f, 0.2f));
            FxParticles.Sort(flash, -30f);
            return new FxPool(root, new[] { 22, 14, 5, 4, 1 }, new bool[5], 14, FxOrient.Full, 1f, true, random);
        }

        public static FxPool GoldSparks(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "GoldSparks");
            var motes = FxParticles.Layer(root, "Motes", m.Get(FxMaterialKind.Ember, 6f), 64, 1f);
            FxParticles.Start(motes, 0.5f, 1.1f, 1.5f, 4.5f, 0.035f, 0.07f);
            FxParticles.Tint(motes, FxPalette.GoldPale, FxPalette.Gold);
            FxParticles.Sphere(motes, 0.25f, Vector3.zero);
            FxParticles.Gravity(motes, 0.5f);
            FxParticles.Drag(motes, 2.2f);
            FxParticles.Noise(motes, 0.4f, 1.2f);
            FxParticles.Colors(motes, FxParticles.Cool(Color.white, FxPalette.Gold, FxPalette.Ember, 0.5f));
            FxParticles.Sort(motes, -20f);

            var glow = FxParticles.Layer(root, "Glow", m.Get(FxMaterialKind.Additive, 3f), 6, 0.3f);
            FxParticles.Start(glow, 0.18f, 0.24f, 0f, 0f, 0.8f, 1f);
            FxParticles.Tint(glow, FxPalette.Gold, FxPalette.GoldPale);
            FxParticles.Sphere(glow, 0.01f, Vector3.zero);
            FxParticles.Grow(glow, 1f, 0.3f);
            FxParticles.Colors(glow, FxParticles.Fade(Color.white, 0f, 0.2f));
            return new FxPool(root, new[] { 18, 1 }, new bool[2], 8, FxOrient.None, 0.9f, true, random);
        }

        public static FxPool LevelUp(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "LevelUp");
            var rise = FxParticles.Layer(root, "Rise", m.Get(FxMaterialKind.Ember, 4f), 48, 0.3f);
            FxParticles.Rate(rise, 90f, 0.3f);
            FxParticles.Start(rise, 0.22f, LevelUpEmberLife, 1.2f, 2.4f, 0.03f, 0.06f);
            FxParticles.Tint(rise, FxPalette.Gold, FxPalette.Slag);
            FxParticles.ConeUp(rise, 18f, 0.7f, 0.05f);
            FxParticles.Noise(rise, 0.3f, 1f);
            FxParticles.Colors(rise, FxParticles.Cool(Color.white, FxPalette.Gold, FxPalette.Ember, 0.55f));
            FxParticles.Sort(rise, -20f);

            var ring = FxParticles.Layer(root, "Ring", m.Get(FxMaterialKind.Ring, 1.6f), 4, 0.8f);
            FxParticles.Start(ring, 0.4f, 0.4f, 0f, 0f, 3.2f, 3.2f);
            FxParticles.Tint(ring, FxPalette.Gold, FxPalette.Slag);
            FxParticles.Sphere(ring, 0.0001f, Vector3.zero);
            FxParticles.Flat(ring);
            FxParticles.Grow(ring, 0.12f, 1f);
            FxParticles.Colors(ring, FxParticles.Fade(Color.white, 0f, 0.35f));
            FxParticles.Sort(ring, 10f);

            var core = FxParticles.Layer(root, "Core", m.Get(FxMaterialKind.Additive, 1.1f), 4, 0.5f);
            FxParticles.Start(core, 0.18f, 0.22f, 0f, 0f, 1.1f, 1.3f);
            FxParticles.Tint(core, FxPalette.Gold, FxPalette.Slag);
            FxParticles.Sphere(core, 0.01f, new Vector3(0f, LevelUpCoreHeight, 0f));
            FxParticles.Grow(core, 1f, 0.4f);
            FxParticles.Colors(core, FxParticles.Fade(Color.white, 0f, 0.25f));
            return new FxPool(root, new[] { 0, 1, 1 }, new[] { true, true, true }, 2, FxOrient.None, 0f, true, random);
        }

        public static FxPool CleanseRing(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "CleanseRing");
            var size = CleanseRadius * 2f / RingPeak;
            var ring = FxParticles.Layer(root, "Ring", m.Get(FxMaterialKind.Ring, 1.1f), 4, 1f);
            FxParticles.Start(ring, CleanseLife, CleanseLife, 0f, 0f, size, size);
            FxParticles.Tint(ring, FxPalette.Gold, FxPalette.Slag);
            FxParticles.Sphere(ring, 0.0001f, Vector3.zero);
            FxParticles.Flat(ring);
            FxParticles.Grow(ring, CleanseCurve(), 1f);
            FxParticles.Colors(ring, FxParticles.Cool(Color.white, FxPalette.Gold, FxPalette.Slag, 0.45f));
            FxParticles.Sort(ring, 10f);

            var speed = (CleanseRadius - CleanseStart) * CleanseDrag;
            var fire = FxParticles.Layer(root, "Fire", m.Get(FxMaterialKind.Fire, 1.15f), 128, 1f);
            FxParticles.Start(fire, 0.6f, 0.9f, speed * 0.92f, speed * 1.04f, 0.38f, 0.66f);
            FxParticles.Tint(fire, FxPalette.Gold, FxPalette.Slag);
            FxParticles.Ring(fire, CleanseStart, 0f, 0.2f);
            FxParticles.Drag(fire, CleanseDrag);
            FxParticles.Gravity(fire, -0.6f);
            FxParticles.Grow(fire, 0.6f, 1.3f);
            FxParticles.Spin(fire, 1.5f);
            FxParticles.Colors(fire, FxParticles.Fire(Color.white, FxPalette.Gold, FxPalette.Slag, 0.08f));
            FxParticles.Sort(fire, -10f);

            var embers = FxParticles.Layer(root, "Embers", m.Get(FxMaterialKind.Ember, 4f), 64, 1f);
            FxParticles.Start(embers, 1.2f, 2.2f, speed * 0.8f, speed, 0.03f, 0.06f);
            FxParticles.Tint(embers, FxPalette.Gold, FxPalette.Ember);
            FxParticles.Ring(embers, CleanseStart, 0f, 0.3f);
            FxParticles.Drag(embers, CleanseDrag);
            FxParticles.Gravity(embers, -0.5f);
            FxParticles.Noise(embers, 0.6f, 0.8f);
            FxParticles.Colors(embers, FxParticles.Cool(Color.white, FxPalette.Gold, FxPalette.Slag, 0.6f));
            FxParticles.Sort(embers, -20f);
            return new FxPool(root, new[] { 1, 48, 30 }, new[] { true, true, true }, 3, FxOrient.None, 0f, true, random);
        }

        public static FxPool WolfTransform(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "WolfTransform");
            var vortex = FxParticles.Layer(root, "Vortex", m.Get(FxMaterialKind.Smoke), 96, 0.7f);
            FxParticles.Rate(vortex, 70f, 0.7f);
            FxParticles.Start(vortex, 0.8f, 1.3f, 0f, 0.2f, 0.6f, 1.1f);
            FxParticles.Tint(vortex, new Color(0.05f, 0.045f, 0.045f, 0.8f), new Color(0.1f, 0.07f, 0.06f, 0.7f));
            FxParticles.Ring(vortex, 1.2f, 0.3f, -0.8f);
            FxParticles.Velocity(vortex, new Vector3(0f, 1.6f, 0f), new Vector3(0f, 2.6f, 0f), 5f, -0.8f);
            FxParticles.Grow(vortex, 0.6f, 1.6f);
            FxParticles.Spin(vortex, 1.2f);
            FxParticles.Colors(vortex, FxParticles.Fade(Color.white, 0.12f, 0.5f));
            FxParticles.Sort(vortex, 25f);

            var embers = FxParticles.Layer(root, "Embers", m.Get(FxMaterialKind.Spark, 5f), 64, 1f);
            FxParticles.Start(embers, 0.6f, 1.2f, 0.5f, 1.5f, 0.03f, 0.06f);
            FxParticles.Tint(embers, FxPalette.Ember, FxPalette.WolfRed);
            FxParticles.Ring(embers, 1f, 0.5f, -0.6f);
            FxParticles.Velocity(embers, new Vector3(0f, 2f, 0f), new Vector3(0f, 4f, 0f), 6f, -0.5f);
            FxParticles.Stretch(embers, 0.04f, 1f);
            FxParticles.Noise(embers, 0.5f, 1f);
            FxParticles.Colors(embers, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.5f));
            FxParticles.Sort(embers, -20f);

            var dust = FxParticles.Layer(root, "Dust Ring", m.Get(FxMaterialKind.Dust), 48, 1f);
            FxParticles.Start(dust, 0.7f, 1.1f, 7f, 9f, 0.7f, 1.2f);
            FxParticles.Tint(dust, FxPalette.Alpha(FxPalette.Dust, 0.6f), FxPalette.Alpha(FxPalette.DustDark, 0.5f));
            FxParticles.Ring(dust, 0.5f, 0f, 0.15f);
            FxParticles.Drag(dust, 3.5f);
            FxParticles.Grow(dust, 0.6f, 1.5f);
            FxParticles.Spin(dust, 0.8f);
            FxParticles.Colors(dust, FxParticles.Fade(Color.white, 0.05f, 0.4f));
            FxParticles.Sort(dust, 30f);

            var flash = FxParticles.Layer(root, "Flash", m.Get(FxMaterialKind.Additive, 4f), 4, 0.3f);
            FxParticles.Start(flash, 0.16f, 0.2f, 0f, 0f, 2.4f, 2.8f);
            FxParticles.Tint(flash, FxPalette.WolfRed, FxPalette.Ember);
            FxParticles.Sphere(flash, 0.01f, Vector3.zero);
            FxParticles.Grow(flash, 0.5f, 1f);
            FxParticles.Colors(flash, FxParticles.Fade(Color.white, 0f, 0.25f));
            FxParticles.Sort(flash, -30f);
            return new FxPool(root, new[] { 0, 36, 30, 1 }, new[] { false, false, true, false }, 3, FxOrient.None, 1f, true, random);
        }

        public static FxPool BoltTrail(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "BoltTrail");
            var wisps = FxParticles.Layer(root, "Wisps", m.Get(FxMaterialKind.Smoke), 32, 0.3f);
            FxParticles.Start(wisps, 0.3f, 0.5f, 0.1f, 0.4f, 0.12f, 0.22f);
            FxParticles.Tint(wisps, new Color(0.7f, 0.68f, 0.64f, 0.28f), new Color(0.55f, 0.52f, 0.5f, 0.2f));
            FxParticles.Box(wisps, new Vector3(0.05f, 0.05f, 2.4f), new Vector3(0f, 0f, 1.2f));
            FxParticles.Grow(wisps, 0.6f, 1.6f);
            FxParticles.Spin(wisps, 1f);
            FxParticles.Colors(wisps, FxParticles.Fade(Color.white, 0.05f, 0.3f));
            return new FxPool(root, new[] { 5 }, new bool[1], 10, FxOrient.Full, 1.1f, true, random);
        }

        public static FxPool SlagSplash(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "SlagSplash");
            var droplets = FxParticles.Layer(root, "Droplets", m.Get(FxMaterialKind.Spark, 5f), 64, 1f);
            FxParticles.Start(droplets, 0.5f, 0.9f, 3f, 6.5f, 0.06f, 0.12f);
            FxParticles.Tint(droplets, FxPalette.SlagHot, FxPalette.Slag);
            FxParticles.ConeUp(droplets, 50f, 0.15f, 0.05f);
            FxParticles.Gravity(droplets, 2.5f);
            FxParticles.Stretch(droplets, 0.03f, 1f);
            FxParticles.Collide(droplets, ground, 0.15f, 0.7f, 0.4f);
            FxParticles.Colors(droplets, FxParticles.Cool(Color.white, FxPalette.Slag, FxPalette.EmberDeep, 0.6f));
            FxParticles.Sort(droplets, -20f);

            var sparks = FxParticles.Layer(root, "Sparks", m.Get(FxMaterialKind.Spark, 7f), 48, 1f);
            FxParticles.Start(sparks, 0.2f, 0.45f, 5f, 11f, 0.03f, 0.05f);
            FxParticles.Tint(sparks, FxPalette.SlagHot, FxPalette.GoldPale);
            FxParticles.ConeUp(sparks, 65f, 0.1f, 0.05f);
            FxParticles.Gravity(sparks, 1.5f);
            FxParticles.Drag(sparks, 2f);
            FxParticles.Stretch(sparks, 0.03f, 1f);
            FxParticles.Colors(sparks, FxParticles.Cool(Color.white, FxPalette.Slag, FxPalette.EmberDeep, 0.5f));
            FxParticles.Sort(sparks, -25f);

            var fire = FxParticles.Layer(root, "Fire", m.Get(FxMaterialKind.Fire, 3f), 96, 3f);
            FxParticles.Rate(fire, 22f, 3f);
            FxParticles.Start(fire, 0.4f, 0.8f, 0.6f, 1.5f, 0.35f, 0.65f);
            FxParticles.Tint(fire, FxPalette.SlagHot, FxPalette.Slag);
            FxParticles.ConeUp(fire, 15f, 0.45f, 0.05f);
            FxParticles.Grow(fire, 1f, 0.3f);
            FxParticles.Spin(fire, 1.5f);
            FxParticles.Noise(fire, 0.4f, 1.5f);
            FxParticles.Colors(fire, FxParticles.Fire(Color.white, FxPalette.Slag, FxPalette.EmberDeep, 0.1f));
            FxParticles.Sort(fire, -10f);

            var smoke = FxParticles.Layer(root, "Smoke", m.Get(FxMaterialKind.Smoke), 32, 3f);
            FxParticles.Rate(smoke, 6f, 3f);
            FxParticles.Start(smoke, 1.2f, 2f, 0.8f, 1.5f, 0.5f, 0.9f);
            FxParticles.Tint(smoke, FxPalette.Alpha(FxPalette.Soot, 0.45f), FxPalette.Alpha(FxPalette.RustDark, 0.35f));
            FxParticles.ConeUp(smoke, 18f, 0.35f, 0.4f);
            FxParticles.Grow(smoke, 0.7f, 2.2f);
            FxParticles.Spin(smoke, 0.4f);
            FxParticles.Noise(smoke, 0.3f, 0.6f);
            FxParticles.Colors(smoke, FxParticles.Fade(Color.white, 0.12f, 0.45f));
            FxParticles.Sort(smoke, 30f);

            var pool = FxParticles.Layer(root, "Pool", m.Get(FxMaterialKind.Glow, 3f), 4, 3f);
            FxParticles.Start(pool, 3f, 3f, 0f, 0f, 1.4f, 1.4f);
            FxParticles.Tint(pool, FxPalette.Slag, FxPalette.Ember);
            FxParticles.Sphere(pool, 0.0001f, new Vector3(0f, 0.04f, 0f));
            FxParticles.Flat(pool);
            FxParticles.Colors(pool, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.7f));
            FxParticles.Sort(pool, 70f);
            return new FxPool(root, new[] { 18, 14, 0, 0, 1 }, new[] { true, true, true, true, true }, 8, FxOrient.None, 0f, true, random);
        }

        public static FxPool Embers(Transform parent, FxMaterials m, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "Embers");
            var embers = FxParticles.Layer(root, "Embers", m.Get(FxMaterialKind.Ember, 6f), 48, 1f);
            FxParticles.Start(embers, 0.8f, 1.4f, 0.4f, 1.6f, 0.025f, 0.05f);
            FxParticles.Tint(embers, FxPalette.Ember, FxPalette.Slag);
            FxParticles.ConeUp(embers, 30f, 0.25f, 0f);
            FxParticles.Gravity(embers, -0.35f);
            FxParticles.Noise(embers, 0.6f, 1.2f);
            FxParticles.Colors(embers, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.5f));
            FxParticles.Sort(embers, -20f);
            return new FxPool(root, new[] { 10 }, new bool[1], 12, FxOrient.None, 0f, true, random);
        }

        public static FxPool MouthCollapse(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "MouthCollapse");
            var debris = FxParticles.Layer(root, "Debris", m.Get(FxMaterialKind.Flake), 96, 1.5f);
            FxParticles.Start(debris, 1f, 1.8f, 2f, 5f, 0.1f, 0.3f);
            FxParticles.Tint(debris, FxPalette.Stone, FxPalette.RustDark);
            FxParticles.Hemisphere(debris, 3.2f, new Vector3(0f, 0.2f, 0f));
            FxParticles.Gravity(debris, 2.2f);
            FxParticles.Spin(debris, 6f);
            FxParticles.Collide(debris, ground, 0.2f, 0.6f, 0f);
            FxParticles.Colors(debris, FxParticles.Fade(Color.white, 0f, 0.85f));

            var dust = FxParticles.Layer(root, "Dust", m.Get(FxMaterialKind.Dust), 48, 1.5f);
            FxParticles.Start(dust, 1.6f, 2.6f, 0.5f, 2f, 1.2f, 2.2f);
            FxParticles.Tint(dust, FxPalette.Alpha(FxPalette.Dust, 0.6f), FxPalette.Alpha(FxPalette.DustDark, 0.55f));
            FxParticles.Ring(dust, 3.2f, 1f, 0.3f);
            FxParticles.Drag(dust, 1.2f);
            FxParticles.Grow(dust, 0.6f, 2f);
            FxParticles.Spin(dust, 0.5f);
            FxParticles.Colors(dust, FxParticles.Fade(Color.white, 0.06f, 0.45f));
            FxParticles.Sort(dust, 25f);

            var fire = FxParticles.Layer(root, "Fire", m.Get(FxMaterialKind.Fire, 1.6f), 128, 2.5f);
            FxParticles.Rate(fire, 36f, 2.5f);
            FxParticles.Start(fire, 0.5f, 0.9f, 1f, 2.2f, 0.5f, 0.9f);
            FxParticles.Tint(fire, FxPalette.Slag, FxPalette.Ember);
            FxParticles.ConeUp(fire, 20f, 2.6f, 0.05f);
            FxParticles.Grow(fire, 1f, 0.3f);
            FxParticles.Spin(fire, 1.5f);
            FxParticles.Noise(fire, 0.4f, 1.2f);
            FxParticles.Colors(fire, FxParticles.Fire(Color.white, FxPalette.Slag, FxPalette.EmberDeep, 0.1f));
            FxParticles.Sort(fire, -10f);

            var smoke = FxParticles.Layer(root, "Smoke", m.Get(FxMaterialKind.Smoke), 48, 2.8f);
            FxParticles.Rate(smoke, 12f, 2.8f);
            FxParticles.Start(smoke, 1.8f, 2.8f, 1.5f, 2.5f, 0.8f, 1.4f);
            FxParticles.Tint(smoke, FxPalette.Alpha(FxPalette.Soot, 0.5f), FxPalette.Alpha(FxPalette.AshDark, 0.4f));
            FxParticles.ConeUp(smoke, 15f, 2f, 0.5f);
            FxParticles.Grow(smoke, 0.7f, 2.5f);
            FxParticles.Spin(smoke, 0.4f);
            FxParticles.Noise(smoke, 0.3f, 0.5f);
            FxParticles.Colors(smoke, FxParticles.Fade(Color.white, 0.1f, 0.45f));
            FxParticles.Sort(smoke, 30f);

            var sparks = FxParticles.Layer(root, "Sparks", m.Get(FxMaterialKind.Spark, 4f), 48, 1f);
            FxParticles.Start(sparks, 0.4f, 0.9f, 4f, 9f, 0.03f, 0.06f);
            FxParticles.Tint(sparks, FxPalette.Slag, FxPalette.Ember);
            FxParticles.ConeUp(sparks, 40f, 2f, 0.1f);
            FxParticles.Gravity(sparks, 1.4f);
            FxParticles.Stretch(sparks, 0.03f, 1f);
            FxParticles.Colors(sparks, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.5f));
            FxParticles.Sort(sparks, -25f);
            return new FxPool(root, new[] { 56, 24, 0, 0, 30 }, new[] { true, true, true, true, true }, 2, FxOrient.None, 0f, true, random);
        }

        public static FxPool RiseDust(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "RiseDust");
            var puffs = FxParticles.Layer(root, "Puffs", m.Get(FxMaterialKind.Dust), 48, 1.2f);
            FxParticles.Start(puffs, 0.9f, 1.6f, 0.35f, 1.1f, 0.45f, 0.85f);
            FxParticles.Tint(puffs, FxPalette.Alpha(FxPalette.GraveDust, 0.6f), FxPalette.Alpha(FxPalette.DustDark, 0.5f));
            FxParticles.Ring(puffs, 0.6f, 0.7f, 0.06f);
            FxParticles.Velocity(puffs, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.3f, 0f), 0f, 0f);
            FxParticles.Grow(puffs, 0.5f, 1.5f);
            FxParticles.Spin(puffs, 0.6f);
            FxParticles.Drag(puffs, 1.8f);
            FxParticles.Colors(puffs, FxParticles.Fade(Color.white, 0.12f, 0.4f));
            FxParticles.Sort(puffs, 20f);

            var flakes = FxParticles.Layer(root, "Flakes", m.Get(FxMaterialKind.Flake), 32, 0.6f);
            FxParticles.Start(flakes, 0.6f, 1.1f, 1.2f, 2.8f, 0.04f, 0.1f);
            FxParticles.Tint(flakes, FxPalette.Rust, FxPalette.Soot);
            FxParticles.ConeUp(flakes, 35f, 0.5f, 0.05f);
            FxParticles.Gravity(flakes, 1.8f);
            FxParticles.Spin(flakes, 7f);
            FxParticles.Collide(flakes, ground, 0.2f, 0.6f, 0f);
            FxParticles.Colors(flakes, FxParticles.Fade(Color.white, 0f, 0.8f));

            var glints = FxParticles.Layer(root, "Glints", m.Get(FxMaterialKind.Ember, 3.5f), 16, 0.6f);
            FxParticles.Start(glints, 0.5f, 1f, 0.4f, 1.2f, 0.025f, 0.045f);
            FxParticles.Tint(glints, FxPalette.Ember, FxPalette.Slag);
            FxParticles.ConeUp(glints, 30f, 0.5f, 0.1f);
            FxParticles.Gravity(glints, -0.15f);
            FxParticles.Noise(glints, 0.4f, 1f);
            FxParticles.Colors(glints, FxParticles.Cool(Color.white, FxPalette.Ember, FxPalette.EmberDeep, 0.4f));
            FxParticles.Sort(glints, -20f);
            return new FxPool(root, new[] { 8, 10, 4 }, new[] { true, true, true }, 10, FxOrient.None, 0f, true, random);
        }

        public static FxPool GraveSettle(Transform parent, FxMaterials m, Transform ground, SeededRandom random)
        {
            var root = FxParticles.Root(parent, "GraveSettle");
            var clods = FxParticles.Layer(root, "Clods", m.Get(FxMaterialKind.Flake), 48, 1.4f);
            FxParticles.Rate(clods, 26f, 1.1f);
            FxParticles.Start(clods, 0.7f, 1.2f, 0.9f, 2.2f, 0.06f, 0.15f);
            FxParticles.Tint(clods, FxPalette.GraveClod, FxPalette.GraveEarth);
            FxParticles.BoxUp(clods, new Vector3(1.4f, 0.1f, 3f), new Vector3(0f, 0.3f, 0f), 0.45f);
            FxParticles.Gravity(clods, 2.4f);
            FxParticles.Spin(clods, 6f);
            FxParticles.Collide(clods, ground, 0.15f, 0.7f, 0f);
            FxParticles.Colors(clods, FxParticles.Fade(Color.white, 0f, 0.8f));

            var sift = FxParticles.Layer(root, "Sift", m.Get(FxMaterialKind.Flake), 64, 1.4f);
            FxParticles.Rate(sift, 26f, 1.2f);
            FxParticles.Start(sift, 0.5f, 0.9f, 0.1f, 0.6f, 0.015f, 0.035f);
            FxParticles.Tint(sift, FxPalette.GraveDust, FxPalette.DustDark);
            FxParticles.BoxUp(sift, new Vector3(1.2f, 0.05f, 3f), new Vector3(0f, 0.45f, 0f), 1f);
            FxParticles.Gravity(sift, 1.6f);
            FxParticles.Spin(sift, 4f);
            FxParticles.Collide(sift, ground, 0f, 0.9f, 0.5f);
            FxParticles.Colors(sift, FxParticles.Fade(Color.white, 0f, 0.75f));

            var puffs = FxParticles.Layer(root, "Puffs", m.Get(FxMaterialKind.Dust), 32, 1.4f);
            FxParticles.Start(puffs, 1.1f, 1.8f, 0.2f, 0.6f, 0.4f, 0.75f);
            FxParticles.Tint(puffs, FxPalette.Alpha(FxPalette.Dust, 0.42f), FxPalette.Alpha(FxPalette.GraveDust, 0.36f));
            FxParticles.BoxUp(puffs, new Vector3(1.8f, 0.1f, 3.4f), new Vector3(0f, 0.12f, 0f), 0.6f);
            FxParticles.Gravity(puffs, 0.12f);
            FxParticles.Grow(puffs, 0.6f, 1.5f);
            FxParticles.Spin(puffs, 0.4f);
            FxParticles.Drag(puffs, 2.2f);
            FxParticles.Colors(puffs, FxParticles.Fade(Color.white, 0.15f, 0.35f));
            FxParticles.Sort(puffs, 20f);
            return new FxPool(root, new[] { 0, 0, 7 }, new[] { true, true, true }, 10, FxOrient.Flat, 0f, true, random);
        }

        private static AnimationCurve CleanseCurve()
        {
            const int keys = 8;
            var frames = new Keyframe[keys];
            var travel = CleanseRadius - CleanseStart;
            var rate = CleanseDrag * CleanseLife;
            for (var i = 0; i < keys; i++)
            {
                var u = (float)i / (keys - 1);
                var decay = Mathf.Exp(-rate * u);
                var radius = CleanseStart + travel * (1f - decay);
                var slope = travel * rate * decay / CleanseRadius;
                frames[i] = new Keyframe(u, radius / CleanseRadius, slope, slope);
            }

            return new AnimationCurve(frames);
        }
    }
}
