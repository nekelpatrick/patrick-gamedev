using UnityEngine;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core
{
    public static class ParticleBuilder
    {
        public const float DefaultMaxParticleSize = 3f;
        public const float DefaultNoiseScrollSpeed = 0.35f;
        public const float DefaultCollisionRadiusScale = 0.4f;
        public const float DefaultDragLimit = 500f;
        public const float DefaultLoopDuration = 5f;
        private const float MinDuration = 0.05f;
        private const float MinShapeRadius = 0.0001f;
        private const float LayerShapeRadius = 0.05f;
        private const float MinGrowPeak = 0.0001f;
        private const float GrowSlope = 1.6f;
        private const float FullTurn = Mathf.PI * 2f;
        private const float PresetMaxParticleSize = 0.6f;
        private const float PresetNoiseScrollSpeed = 0.6f;
        private const float PresetMinConeRadius = 0.01f;
        private const float PresetGrowMiddleTime = 0.3f;
        private const float EmberLifeMin = 1.6f;
        private const float EmberLifeMax = 3.4f;
        private const float SmokeLifeMin = 4f;
        private const float SmokeLifeMax = 7f;

        public static Transform Root(Transform parent, string name)
        {
            var host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            return host.transform;
        }

        public static ParticleSystem Layer(Transform parent, string name, Material material, int maxParticles, float duration, float maxParticleSize = DefaultMaxParticleSize)
        {
            var host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = Mathf.Max(MinDuration, duration);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = maxParticles;
            main.startDelay = 0f;
            main.startLifetime = 1f;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startRotation = 0f;
            main.gravityModifier = 0f;
            var emission = system.emission;
            emission.enabled = false;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = LayerShapeRadius;
            shape.radiusThickness = 1f;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = maxParticleSize;
            renderer.enabled = material != null;
            host.SetActive(true);
            return system;
        }

        public static void Start(ParticleSystem system, float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax)
        {
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        }

        public static void Tint(ParticleSystem system, Color color)
        {
            var main = system.main;
            main.startColor = color;
        }

        public static void Tint(ParticleSystem system, Color a, Color b)
        {
            var main = system.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        }

        public static void Gravity(ParticleSystem system, float gravity)
        {
            var main = system.main;
            main.gravityModifier = gravity;
        }

        public static void Spin(ParticleSystem system, float spin)
        {
            var main = system.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, FullTurn);
            var rotation = system.rotationOverLifetime;
            if (!(spin > 0f))
            {
                rotation.enabled = false;
                rotation.z = new ParticleSystem.MinMaxCurve(0f);
                return;
            }
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-spin, spin);
        }

        public static void Rate(ParticleSystem system, float perSecond, float duration)
        {
            var main = system.main;
            main.duration = Mathf.Max(MinDuration, duration);
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = perSecond;
        }

        public static void Loop(ParticleSystem system, float perSecond, float duration = DefaultLoopDuration, bool prewarm = false)
        {
            var main = system.main;
            main.loop = true;
            main.duration = Mathf.Max(MinDuration, duration);
            main.prewarm = prewarm;
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = perSecond;
        }

        public static void SetRate(ParticleSystem system, float perSecond)
        {
            if (system == null)
            {
                return;
            }
            var emission = system.emission;
            emission.rateOverTime = perSecond;
        }

        public static void Colors(ParticleSystem system, Gradient gradient)
        {
            var colors = system.colorOverLifetime;
            colors.enabled = true;
            colors.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        public static void Grow(ParticleSystem system, float start, float end)
        {
            var peak = Mathf.Max(MinGrowPeak, Mathf.Max(start, end));
            var curve = new AnimationCurve(new Keyframe(0f, start / peak, 0f, (end - start) / peak * GrowSlope), new Keyframe(1f, end / peak, 0f, 0f));
            Grow(system, curve, peak);
        }

        public static void Grow(ParticleSystem system, float start, float middleTime, float middle, float end)
        {
            var curve = new AnimationCurve(new Keyframe(0f, start), new Keyframe(middleTime, middle), new Keyframe(1f, end));
            Grow(system, curve, 1f);
        }

        public static void Grow(ParticleSystem system, AnimationCurve curve, float multiplier)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(multiplier, curve);
        }

        public static void Pop(ParticleSystem system, float start, float peakTime, float end)
        {
            Grow(system, start, peakTime, 1f, end);
        }

        public static void Drag(ParticleSystem system, float drag, float limit = DefaultDragLimit)
        {
            var limiter = system.limitVelocityOverLifetime;
            limiter.enabled = true;
            limiter.limit = limit;
            limiter.dampen = 0f;
            limiter.drag = drag;
            limiter.multiplyDragByParticleSize = false;
            limiter.multiplyDragByParticleVelocity = false;
        }

        public static void Noise(ParticleSystem system, float strength, float frequency, float scrollSpeed = DefaultNoiseScrollSpeed)
        {
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = scrollSpeed;
            noise.damping = true;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        public static void Velocity(ParticleSystem system, Vector3 min, Vector3 max, float orbitalY, float radial)
        {
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(min.x, max.x);
            velocity.y = new ParticleSystem.MinMaxCurve(min.y, max.y);
            velocity.z = new ParticleSystem.MinMaxCurve(min.z, max.z);
            velocity.orbitalX = 0f;
            velocity.orbitalY = orbitalY;
            velocity.orbitalZ = 0f;
            velocity.radial = radial;
        }

        public static void Drift(ParticleSystem system, Vector3 velocity)
        {
            var drift = system.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(velocity.x);
            drift.y = new ParticleSystem.MinMaxCurve(velocity.y);
            drift.z = new ParticleSystem.MinMaxCurve(velocity.z);
        }

        public static void Collide(ParticleSystem system, Transform ground, float bounce, float dampen, float lifetimeLoss, float radiusScale = DefaultCollisionRadiusScale)
        {
            if (ground == null)
            {
                return;
            }
            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.AddPlane(ground);
            collision.bounce = bounce;
            collision.dampen = dampen;
            collision.lifetimeLoss = lifetimeLoss;
            collision.radiusScale = radiusScale;
            collision.sendCollisionMessages = false;
        }

        public static void Stretch(ParticleSystem system, float velocityScale, float lengthScale)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = velocityScale;
            renderer.lengthScale = lengthScale;
            renderer.cameraVelocityScale = 0f;
        }

        public static void Flat(ParticleSystem system)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        }

        public static void Sort(ParticleSystem system, float fudge)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sortingFudge = fudge;
        }

        public static void Sphere(ParticleSystem system, float radius, Vector3 position)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.position = position;
            shape.rotation = Vector3.zero;
        }

        public static void Hemisphere(ParticleSystem system, float radius, Vector3 position)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.position = position;
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }

        public static void Cone(ParticleSystem system, float angle, float radius, Vector3 position, Vector3 rotation)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = Mathf.Max(MinShapeRadius, radius);
            shape.radiusThickness = 1f;
            shape.position = position;
            shape.rotation = rotation;
        }

        public static void ConeUp(ParticleSystem system, float angle, float radius, float height)
        {
            Cone(system, angle, radius, new Vector3(0f, height, 0f), new Vector3(-90f, 0f, 0f));
        }

        public static void Ring(ParticleSystem system, float radius, float thickness, float height)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(MinShapeRadius, radius);
            shape.radiusThickness = thickness;
            shape.arc = 360f;
            shape.position = new Vector3(0f, height, 0f);
            shape.rotation = new Vector3(90f, 0f, 0f);
        }

        public static void Box(ParticleSystem system, Vector3 size, Vector3 position)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            shape.position = position;
            shape.rotation = Vector3.zero;
            shape.randomDirectionAmount = 1f;
        }

        public static void Burst(ParticleSystem system, int count)
        {
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 0, short.MaxValue)) });
        }

        public static void SubOnCollision(ParticleSystem parent, ParticleSystem child)
        {
            var sub = parent.subEmitters;
            sub.enabled = true;
            sub.AddSubEmitter(child, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
        }

        public static ParticleSystem Flames(Transform parent, Vector3 position, float scale, Material material)
        {
            if (material == null)
            {
                return null;
            }
            var system = Emitter(parent, "Flames", position, material, Mathf.RoundToInt(70f * scale), out var renderer);
            Loop(system, 34f * scale, 1f, true);
            Start(system, 0.42f, 0.85f, 0.45f * scale, 1.25f * scale, 0.32f * scale, 0.68f * scale);
            Spin(system, 1.6f);
            Tint(system, new Color(1f, 0.72f, 0.38f, 1f));
            Gravity(system, -0.1f);
            ConeUp(system, 9f, Mathf.Max(PresetMinConeRadius, 0.2f * scale), 0f);
            Colors(system, ParticleGradients.Flare(new Color(1f, 0.93f, 0.72f), new Color(1f, 0.52f, 0.15f), new Color(0.45f, 0.1f, 0.03f), 0.1f, 0.5f, 0.9f));
            Grow(system, 0.55f, PresetGrowMiddleTime, 1f, 0.12f);
            Noise(system, 0.32f * scale, 1.4f, PresetNoiseScrollSpeed);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.None;
            system.gameObject.SetActive(true);
            return system;
        }

        public static ParticleSystem Embers(Transform parent, Vector3 position, float scale, float rate, float radius, float speed, Vector3 wind, Material material, int? maxParticles = null)
        {
            if (material == null)
            {
                return null;
            }
            var system = Emitter(parent, "Embers", position, material, maxParticles ?? Capacity(rate, EmberLifeMax), out var renderer);
            Loop(system, rate, 2f, true);
            Start(system, EmberLifeMin, EmberLifeMax, 0.5f * speed, 1.7f * speed, 0.03f * scale, 0.075f * scale);
            Tint(system, new Color(1f, 0.66f, 0.26f, 1f), new Color(1f, 0.36f, 0.08f, 1f));
            Gravity(system, -0.06f);
            ConeUp(system, 24f, Mathf.Max(PresetMinConeRadius, radius), 0f);
            Colors(system, ParticleGradients.Flare(new Color(1f, 0.85f, 0.55f), new Color(1f, 0.45f, 0.12f), new Color(0.6f, 0.12f, 0.03f), 0.05f, 0.45f, 1f));
            Noise(system, 0.9f, 0.7f, PresetNoiseScrollSpeed);
            if (wind != Vector3.zero)
            {
                Drift(system, wind);
            }
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 1.6f;
            renderer.sortMode = ParticleSystemSortMode.None;
            system.gameObject.SetActive(true);
            return system;
        }

        public static ParticleSystem Smoke(Transform parent, Vector3 position, float scale, float rate, Color color, Vector3 wind, Material material, int? maxParticles = null)
        {
            if (material == null)
            {
                return null;
            }
            var system = Emitter(parent, "Smoke", position, material, maxParticles ?? Capacity(rate, SmokeLifeMax), out var renderer);
            Loop(system, rate, 4f, true);
            Start(system, SmokeLifeMin, SmokeLifeMax, 0.35f * scale, 0.8f * scale, 0.8f * scale, 1.5f * scale);
            Spin(system, 0.35f);
            Tint(system, color);
            Gravity(system, -0.02f);
            ConeUp(system, 12f, Mathf.Max(PresetMinConeRadius, 0.3f * scale), 0f);
            Colors(system, ParticleGradients.Puff(Color.white, new Color(0.8f, 0.78f, 0.76f)));
            Grow(system, 0.55f, PresetGrowMiddleTime, 1.4f, 2.4f);
            Noise(system, 0.25f, 0.35f, PresetNoiseScrollSpeed);
            if (wind != Vector3.zero)
            {
                Drift(system, wind);
            }
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            system.gameObject.SetActive(true);
            return system;
        }

        private static int Capacity(float rate, float longestLife)
        {
            return Mathf.Max(1, Mathf.CeilToInt(rate * longestLife));
        }

        private static ParticleSystem Emitter(Transform parent, string name, Vector3 position, Material material, int maxParticles, out ParticleSystemRenderer renderer)
        {
            var host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            host.transform.position = position;
            var system = host.AddComponent<ParticleSystem>();
            renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = PresetMaxParticleSize;
            var main = system.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = maxParticles;
            return system;
        }
    }
}
