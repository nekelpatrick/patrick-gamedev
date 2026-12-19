using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    public static class ParticleKit
    {
        public static ParticleSystem Flames(Transform parent, Vector3 position, float scale, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Flames", position, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 1f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f * scale, 1.25f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f * scale, 0.68f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 0.72f, 0.38f, 1f);
            main.gravityModifier = -0.1f;
            main.maxParticles = Mathf.RoundToInt(70f * scale);
            var emission = system.emission;
            emission.rateOverTime = 34f * scale;
            Cone(system, 9f, 0.2f * scale);
            Fade(system, new Color(1f, 0.93f, 0.72f), new Color(1f, 0.52f, 0.15f), new Color(0.45f, 0.1f, 0.03f), 0.1f, 0.5f, 0.9f);
            Grow(system, 0.55f, 1f, 0.12f);
            Spin(system, 1.6f);
            Turbulence(system, 0.32f * scale, 1.4f);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.None;
            host.SetActive(true);
            return system;
        }

        public static ParticleSystem Embers(Transform parent, Vector3 position, float scale, float rate, float radius, float speed, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Embers", position, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 2f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * speed, 1.7f * speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f * scale, 0.075f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.66f, 0.26f, 1f), new Color(1f, 0.36f, 0.08f, 1f));
            main.gravityModifier = -0.06f;
            main.maxParticles = 220;
            var emission = system.emission;
            emission.rateOverTime = rate;
            Cone(system, 24f, radius);
            Fade(system, new Color(1f, 0.85f, 0.55f), new Color(1f, 0.45f, 0.12f), new Color(0.6f, 0.12f, 0.03f), 0.05f, 0.45f, 1f);
            Turbulence(system, 0.9f, 0.7f);
            Drift(system, new Vector3(0.35f, 0.15f, 0.12f));
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 1.6f;
            renderer.sortMode = ParticleSystemSortMode.None;
            host.SetActive(true);
            return system;
        }

        public static ParticleSystem EmberField(Transform parent, Vector3 center, Vector3 size, float rate, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Ember Field", center, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 3f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.22f, 1f), new Color(1f, 0.3f, 0.07f, 1f));
            main.gravityModifier = -0.04f;
            main.maxParticles = Mathf.Clamp(Mathf.RoundToInt(rate * 4.5f), 20, 400);
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.scale = new Vector3(size.x, size.z, size.y);
            shape.randomDirectionAmount = 0.25f;
            Fade(system, new Color(1f, 0.82f, 0.5f), new Color(1f, 0.42f, 0.1f), new Color(0.55f, 0.1f, 0.03f), 0.05f, 0.45f, 1f);
            Turbulence(system, 0.8f, 0.6f);
            Drift(system, new Vector3(0.3f, 0.12f, 0.2f));
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 1.6f;
            renderer.sortMode = ParticleSystemSortMode.None;
            host.SetActive(true);
            return system;
        }

        public static ParticleSystem Smoke(Transform parent, Vector3 position, float scale, float rate, Color color, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Smoke", position, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 4f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f * scale, 0.8f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.5f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = -0.02f;
            main.maxParticles = 70;
            var emission = system.emission;
            emission.rateOverTime = rate;
            Cone(system, 12f, 0.3f * scale);
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.78f, 0.76f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            Grow(system, 0.55f, 1.4f, 2.4f);
            Spin(system, 0.35f);
            Turbulence(system, 0.25f, 0.35f);
            Drift(system, new Vector3(0.45f, 0f, 0.15f));
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            host.SetActive(true);
            return system;
        }

        public static ParticleSystem FogBank(Transform parent, Vector3 center, Vector3 size, float rate, Color color, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Fog Bank", center, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 6f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = 0f;
            main.maxParticles = Mathf.Clamp(Mathf.RoundToInt(rate * 15f), 20, 240);
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            shape.randomDirectionAmount = 1f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            Spin(system, 0.05f);
            Drift(system, new Vector3(0.18f, 0f, 0.08f));
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            host.SetActive(true);
            return system;
        }

        public static ParticleSystem AshSmoke(Transform parent, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Ash Smoke", Vector3.zero, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 5f;
            main.loop = true;
            main.prewarm = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.09f, 0.07f, 0.058f, 0.7f), new Color(0.14f, 0.11f, 0.09f, 0.55f));
            main.gravityModifier = -0.035f;
            main.maxParticles = 220;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            Cone(system, 35f, 0.6f);
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(0.75f, 0.72f, 0.7f), 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.5f, 0.55f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            Grow(system, 0.5f, 1.2f, 2.1f);
            Spin(system, 0.45f);
            Turbulence(system, 0.3f, 0.45f);
            Drift(system, new Vector3(0.3f, 0.1f, 0.12f));
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.None;
            renderer.maxParticleSize = 0.8f;
            host.SetActive(true);
            return system;
        }

        public static ParticleSystem AshFlecks(Transform parent, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Begin(parent, "Ash Flecks", Vector3.zero, material, out var host, out var renderer);
            var main = system.main;
            main.duration = 5f;
            main.loop = true;
            main.prewarm = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.06f, 0.045f, 0.038f, 1f), new Color(0.13f, 0.095f, 0.075f, 1f));
            main.gravityModifier = 0.05f;
            main.maxParticles = 320;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            Cone(system, 50f, 0.7f);
            Fade(system, new Color(0.9f, 0.88f, 0.86f), Color.white, new Color(0.8f, 0.8f, 0.8f), 0.04f, 0.5f, 1f);
            Spin(system, 3f);
            Turbulence(system, 0.8f, 0.9f);
            Drift(system, new Vector3(0.25f, 0.2f, 0.1f));
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.None;
            host.SetActive(true);
            return system;
        }

        public static void SetRate(ParticleSystem system, float rate)
        {
            if (system == null)
            {
                return;
            }
            var emission = system.emission;
            emission.rateOverTime = rate;
        }

        private static ParticleSystem Begin(Transform parent, string name, Vector3 position, Material material, out GameObject host, out ParticleSystemRenderer renderer)
        {
            host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            host.transform.position = position;
            var system = host.AddComponent<ParticleSystem>();
            renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 0.6f;
            var main = system.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            return system;
        }

        private static void Cone(ParticleSystem system, float angle, float radius)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = Mathf.Max(0.01f, radius);
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }

        private static void Fade(ParticleSystem system, Color start, Color middle, Color end, float fadeIn, float middleTime, float peak)
        {
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, middleTime), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, fadeIn), new GradientAlphaKey(peak * 0.7f, 0.65f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void Grow(ParticleSystem system, float start, float middle, float end)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, start), new Keyframe(0.3f, middle), new Keyframe(1f, end));
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        private static void Spin(ParticleSystem system, float speed)
        {
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-speed, speed);
        }

        private static void Turbulence(ParticleSystem system, float strength, float frequency)
        {
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = new ParticleSystem.MinMaxCurve(strength);
            noise.frequency = frequency;
            noise.scrollSpeed = new ParticleSystem.MinMaxCurve(0.6f);
            noise.damping = true;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        private static void Drift(ParticleSystem system, Vector3 wind)
        {
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(wind.x);
            velocity.y = new ParticleSystem.MinMaxCurve(wind.y);
            velocity.z = new ParticleSystem.MinMaxCurve(wind.z);
        }
    }
}
