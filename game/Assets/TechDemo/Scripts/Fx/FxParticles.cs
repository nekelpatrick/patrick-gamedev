using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    internal static class FxParticles
    {
        public static Transform Root(Transform parent, string name)
        {
            var host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            return host.transform;
        }

        public static ParticleSystem Layer(Transform parent, string name, Material material, int maxParticles, float duration)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = Mathf.Max(0.05f, duration);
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
            shape.radius = 0.05f;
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
            renderer.maxParticleSize = 3f;
            renderer.enabled = material != null;
            return system;
        }

        public static void Start(ParticleSystem system, float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax)
        {
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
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
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            if (spin <= 0f)
            {
                return;
            }

            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-spin, spin);
        }

        public static void Rate(ParticleSystem system, float perSecond, float duration)
        {
            var main = system.main;
            main.duration = Mathf.Max(0.05f, duration);
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = perSecond;
        }

        public static void Loop(ParticleSystem system, float perSecond)
        {
            var main = system.main;
            main.loop = true;
            main.duration = 5f;
            var emission = system.emission;
            emission.enabled = true;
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
            var peak = Mathf.Max(0.0001f, Mathf.Max(start, end));
            var curve = new AnimationCurve(new Keyframe(0f, start / peak, 0f, (end - start) / peak * 1.6f), new Keyframe(1f, end / peak, 0f, 0f));
            Grow(system, curve, peak);
        }

        public static void Grow(ParticleSystem system, AnimationCurve curve, float multiplier)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(multiplier, curve);
        }

        public static void Pop(ParticleSystem system, float start, float peakTime, float end)
        {
            var curve = new AnimationCurve(new Keyframe(0f, start), new Keyframe(peakTime, 1f), new Keyframe(1f, end));
            Grow(system, curve, 1f);
        }

        public static void Drag(ParticleSystem system, float drag)
        {
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 500f;
            limit.dampen = 0f;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        public static void Noise(ParticleSystem system, float strength, float frequency)
        {
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = 0.35f;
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

        public static void Collide(ParticleSystem system, Transform ground, float bounce, float dampen, float lifetimeLoss)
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
            collision.radiusScale = 0.4f;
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

        public static void Cap(ParticleSystem system, float screenShare)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.maxParticleSize = Mathf.Clamp(screenShare, 0.005f, 3f);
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
            shape.radius = Mathf.Max(0.0001f, radius);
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
            shape.radius = Mathf.Max(0.0001f, radius);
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

        public static void BoxUp(ParticleSystem system, Vector3 size, Vector3 position, float spread)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size.x, size.z, size.y);
            shape.position = position;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.randomDirectionAmount = Mathf.Clamp01(spread);
        }

        public static void Burst(ParticleSystem system, int count)
        {
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        }

        public static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float lifetime, Color32 color)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = lifetime,
                startColor = color,
                applyShapeToPosition = false
            };
            system.Emit(emit, 1);
        }

        public static void Age(ParticleSystem system, ParticleSystem.Particle[] buffer, float minShare, float maxShare, PatrickGamedev.Core.SeededRandom random)
        {
            var count = system.GetParticles(buffer);
            for (var i = 0; i < count; i++)
            {
                buffer[i].remainingLifetime = buffer[i].startLifetime * random.Range(minShare, maxShare);
            }

            system.SetParticles(buffer, count);
        }

        public static Color32 Rgba(Color color, float alpha)
        {
            return new Color32(Byte(color.r), Byte(color.g), Byte(color.b), Byte(alpha));
        }

        public static byte Byte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
        }

        public static float Smooth(float edge0, float edge1, float x)
        {
            var t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static void SubOnCollision(ParticleSystem parent, ParticleSystem child)
        {
            var sub = parent.subEmitters;
            sub.enabled = true;
            sub.AddSubEmitter(child, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
        }

        public static Gradient Fade(Color color, float fadeIn, float holdUntil)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.001f, fadeIn)), new GradientAlphaKey(1f, Mathf.Max(fadeIn + 0.001f, holdUntil)), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        public static Gradient Cool(Color start, Color middle, Color end, float holdUntil)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, 0.35f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, Mathf.Clamp(holdUntil, 0.01f, 0.99f)), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        public static Gradient Fire(Color hot, Color middle, Color cool, float fadeIn)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(hot, 0f), new GradientColorKey(middle, 0.3f), new GradientColorKey(cool, 0.75f), new GradientColorKey(cool, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.01f, fadeIn)), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        public static Gradient Blink(Color color)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.15f, 0.27f), new GradientAlphaKey(0.9f, 0.42f),
                    new GradientAlphaKey(0.1f, 0.58f), new GradientAlphaKey(1f, 0.74f), new GradientAlphaKey(0.2f, 0.88f), new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }
    }
}
