using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace PatrickGamedev.Core.Tests
{
    public class ParticleBuilderTests
    {
        private const float Tolerance = 0.0001f;

        private GameObject _root;
        private Material _material;

        [SetUp]
        public void CreateRoot()
        {
            _root = new GameObject("ParticleBuilderTestRoot");
        }

        [TearDown]
        public void DestroyRoot()
        {
            Object.DestroyImmediate(_root);
            if (_material != null)
            {
                Object.DestroyImmediate(_material);
            }
            _material = null;
        }

        [Test]
        public void Root_AnyParent_InactiveChildOfParent()
        {
            var root = ParticleBuilder.Root(_root.transform, "Effect");
            Assert.AreEqual(_root.transform, root.parent);
            Assert.AreEqual("Effect", root.name);
            Assert.IsFalse(root.gameObject.activeSelf);
        }

        [Test]
        public void Layer_NewLayer_EmissionDisabledAndWorldSpace()
        {
            var system = NewLayer();
            var main = system.main;
            Assert.IsFalse(system.emission.enabled);
            AssertConstant(system.emission.rateOverTime, 0f);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, main.simulationSpace);
            Assert.AreEqual(ParticleSystemScalingMode.Hierarchy, main.scalingMode);
            Assert.IsFalse(main.playOnAwake);
            Assert.IsFalse(main.loop);
            Assert.AreEqual(1f, main.duration, Tolerance);
            Assert.AreEqual(32, main.maxParticles);
            Assert.AreEqual(ParticleSystemShapeType.Sphere, system.shape.shapeType);
            Assert.AreEqual(0.05f, system.shape.radius, Tolerance);
        }

        [Test]
        public void Layer_UnderInactiveRoot_HostActiveButHiddenByRoot()
        {
            var system = NewLayer();
            Assert.IsTrue(system.gameObject.activeSelf);
            Assert.IsFalse(system.gameObject.activeInHierarchy);
        }

        [Test]
        public void Layer_ZeroDuration_ClampedToDemoMinimum()
        {
            var system = ParticleBuilder.Layer(NewRoot(), "Layer", null, 8, 0f);
            Assert.AreEqual(0.05f, system.main.duration, Tolerance);
        }

        [Test]
        public void Layer_DefaultArguments_RendererMatchesDemo()
        {
            var renderer = RendererOf(NewLayer());
            Assert.AreEqual(3f, renderer.maxParticleSize, Tolerance);
            Assert.AreEqual(0f, renderer.minParticleSize, Tolerance);
            Assert.AreEqual(ParticleSystemRenderMode.Billboard, renderer.renderMode);
            Assert.AreEqual(ParticleSystemRenderSpace.View, renderer.alignment);
            Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
            Assert.IsFalse(renderer.receiveShadows);
            Assert.AreEqual(LightProbeUsage.Off, renderer.lightProbeUsage);
            Assert.AreEqual(ReflectionProbeUsage.Off, renderer.reflectionProbeUsage);
        }

        [Test]
        public void Layer_CustomMaxParticleSize_OverridesDefault()
        {
            var system = ParticleBuilder.Layer(NewRoot(), "Layer", null, 8, 1f, 0.6f);
            Assert.AreEqual(0.6f, RendererOf(system).maxParticleSize, Tolerance);
        }

        [Test]
        public void Layer_NullMaterial_RendererDisabled()
        {
            Assert.IsFalse(RendererOf(NewLayer()).enabled);
        }

        [Test]
        public void Layer_WithMaterial_RendererEnabledWithMaterial()
        {
            var material = NewMaterial();
            var renderer = RendererOf(ParticleBuilder.Layer(NewRoot(), "Layer", material, 8, 1f));
            Assert.IsTrue(renderer.enabled);
            Assert.AreEqual(material, renderer.sharedMaterial);
        }

        [Test]
        public void Start_MinMaxPairs_RandomBetweenTwoConstants()
        {
            var system = NewLayer();
            ParticleBuilder.Start(system, 0.16f, 0.4f, 7f, 16f, 0.05f, 0.1f);
            var main = system.main;
            AssertRange(main.startLifetime, 0.16f, 0.4f);
            AssertRange(main.startSpeed, 7f, 16f);
            AssertRange(main.startSize, 0.05f, 0.1f);
        }

        [Test]
        public void Tint_OneColor_SingleColorMode()
        {
            var system = NewLayer();
            ParticleBuilder.Tint(system, Color.red);
            var color = system.main.startColor;
            Assert.AreEqual(ParticleSystemGradientMode.Color, color.mode);
            AssertColor(Color.red, color.color);
        }

        [Test]
        public void Tint_TwoColors_RandomBetweenBoth()
        {
            var system = NewLayer();
            ParticleBuilder.Tint(system, Color.red, Color.blue);
            var color = system.main.startColor;
            Assert.AreEqual(ParticleSystemGradientMode.TwoColors, color.mode);
            AssertColor(Color.red, color.colorMin);
            AssertColor(Color.blue, color.colorMax);
        }

        [Test]
        public void Spin_ZeroSpin_RandomStartAngleWithoutRotation()
        {
            var system = NewLayer();
            ParticleBuilder.Spin(system, 0f);
            AssertRange(system.main.startRotation, 0f, Mathf.PI * 2f);
            Assert.IsFalse(system.rotationOverLifetime.enabled);
        }

        [Test]
        public void Spin_PositiveSpin_RotatesBothWays()
        {
            var system = NewLayer();
            ParticleBuilder.Spin(system, 1.6f);
            Assert.IsTrue(system.rotationOverLifetime.enabled);
            AssertRange(system.rotationOverLifetime.z, -1.6f, 1.6f);
        }

        [Test]
        public void Rate_ShortDuration_EmitsWithClampedDuration()
        {
            var system = NewLayer();
            ParticleBuilder.Rate(system, 45f, 0.01f);
            Assert.IsTrue(system.emission.enabled);
            AssertConstant(system.emission.rateOverTime, 45f);
            Assert.AreEqual(0.05f, system.main.duration, Tolerance);
            Assert.IsFalse(system.main.loop);
        }

        [Test]
        public void Loop_DefaultArguments_FiveSecondLoopWithoutPrewarm()
        {
            var system = NewLayer();
            ParticleBuilder.Loop(system, 12f);
            var main = system.main;
            Assert.IsTrue(main.loop);
            Assert.AreEqual(5f, main.duration, Tolerance);
            Assert.IsFalse(main.prewarm);
            Assert.IsTrue(system.emission.enabled);
            AssertConstant(system.emission.rateOverTime, 12f);
        }

        [Test]
        public void Loop_PrewarmWithDuration_AppliesBoth()
        {
            var system = NewLayer();
            ParticleBuilder.Loop(system, 34f, 1f, true);
            Assert.AreEqual(1f, system.main.duration, Tolerance);
            Assert.IsTrue(system.main.prewarm);
        }

        [Test]
        public void SetRate_NullSystem_DoesNothing()
        {
            Assert.DoesNotThrow(() => ParticleBuilder.SetRate(null, 5f));
        }

        [Test]
        public void SetRate_LoopingSystem_ChangesOnlyRate()
        {
            var system = NewLayer();
            ParticleBuilder.Loop(system, 12f, 2f, true);
            ParticleBuilder.SetRate(system, 75f);
            AssertConstant(system.emission.rateOverTime, 75f);
            Assert.IsTrue(system.emission.enabled);
            Assert.AreEqual(2f, system.main.duration, Tolerance);
            Assert.IsTrue(system.main.loop);
            Assert.IsTrue(system.main.prewarm);
        }

        [Test]
        public void Grow_EndLargerThanStart_CurveEndsAtOneWithPeakMultiplier()
        {
            var system = NewLayer();
            ParticleBuilder.Grow(system, 0.6f, 1.4f);
            var size = system.sizeOverLifetime;
            Assert.IsTrue(size.enabled);
            Assert.AreEqual(1.4f, size.size.curveMultiplier, Tolerance);
            var keys = size.size.curve.keys;
            Assert.AreEqual(2, keys.Length);
            AssertKey(keys[0], 0f, 0.4285714f, 0.9142857f);
            AssertKey(keys[1], 1f, 1f, 0f);
        }

        [Test]
        public void Grow_StartLargerThanEnd_ShrinksWithDemoSlope()
        {
            var system = NewLayer();
            ParticleBuilder.Grow(system, 1f, 0.35f);
            var size = system.sizeOverLifetime.size;
            Assert.AreEqual(1f, size.curveMultiplier, Tolerance);
            var keys = size.curve.keys;
            Assert.AreEqual(2, keys.Length);
            AssertKey(keys[0], 0f, 1f, -1.04f);
            AssertKey(keys[1], 1f, 0.35f, 0f);
        }

        [Test]
        public void Grow_BothZero_PeakFloorKeepsCurveFinite()
        {
            var system = NewLayer();
            ParticleBuilder.Grow(system, 0f, 0f);
            var size = system.sizeOverLifetime.size;
            Assert.AreEqual(0.0001f, size.curveMultiplier, 0.000001f);
            var keys = size.curve.keys;
            AssertKey(keys[0], 0f, 0f, 0f);
            AssertKey(keys[1], 1f, 0f, 0f);
        }

        [Test]
        public void Grow_MiddleKey_PassesThroughAllThreeValues()
        {
            var system = NewLayer();
            ParticleBuilder.Grow(system, 0.55f, 0.3f, 1.4f, 2.4f);
            var size = system.sizeOverLifetime.size;
            Assert.AreEqual(1f, size.curveMultiplier, Tolerance);
            Assert.AreEqual(0.55f, size.Evaluate(0f), Tolerance);
            Assert.AreEqual(1.4f, size.Evaluate(0.3f), Tolerance);
            Assert.AreEqual(2.4f, size.Evaluate(1f), Tolerance);
        }

        [Test]
        public void Pop_AnyPeakTime_PeaksAtOne()
        {
            var system = NewLayer();
            ParticleBuilder.Pop(system, 0.55f, 0.06f, 1f);
            var size = system.sizeOverLifetime.size;
            Assert.AreEqual(1f, size.curveMultiplier, Tolerance);
            Assert.AreEqual(0.55f, size.Evaluate(0f), Tolerance);
            Assert.AreEqual(1f, size.Evaluate(0.06f), Tolerance);
            Assert.AreEqual(1f, size.Evaluate(1f), Tolerance);
        }

        [Test]
        public void Drag_DefaultLimit_MatchesDemo()
        {
            var system = NewLayer();
            ParticleBuilder.Drag(system, 3f);
            var limiter = system.limitVelocityOverLifetime;
            Assert.IsTrue(limiter.enabled);
            AssertConstant(limiter.limit, 500f);
            Assert.AreEqual(0f, limiter.dampen, Tolerance);
            AssertConstant(limiter.drag, 3f);
            Assert.IsFalse(limiter.multiplyDragByParticleSize);
            Assert.IsFalse(limiter.multiplyDragByParticleVelocity);
        }

        [Test]
        public void Drag_CustomLimit_OverridesDefault()
        {
            var system = NewLayer();
            ParticleBuilder.Drag(system, 3f, 20f);
            AssertConstant(system.limitVelocityOverLifetime.limit, 20f);
        }

        [Test]
        public void Noise_DefaultScrollSpeed_MatchesDemo()
        {
            var system = NewLayer();
            ParticleBuilder.Noise(system, 0.6f, 1.5f);
            var noise = system.noise;
            Assert.IsTrue(noise.enabled);
            AssertConstant(noise.strength, 0.6f);
            Assert.AreEqual(1.5f, noise.frequency, Tolerance);
            AssertConstant(noise.scrollSpeed, 0.35f);
            Assert.IsTrue(noise.damping);
            Assert.AreEqual(1, noise.octaveCount);
            Assert.AreEqual(ParticleSystemNoiseQuality.Medium, noise.quality);
        }

        [Test]
        public void Noise_CustomScrollSpeed_OverridesDefault()
        {
            var system = NewLayer();
            ParticleBuilder.Noise(system, 0.32f, 1.4f, 0.6f);
            AssertConstant(system.noise.scrollSpeed, 0.6f);
        }

        [Test]
        public void Velocity_Ranges_LocalSpaceWithOrbitAndRadial()
        {
            var system = NewLayer();
            ParticleBuilder.Velocity(system, new Vector3(0.05f, -0.02f, -0.03f), new Vector3(0.2f, 0.04f, 0.03f), 2f, -1f);
            var velocity = system.velocityOverLifetime;
            Assert.IsTrue(velocity.enabled);
            Assert.AreEqual(ParticleSystemSimulationSpace.Local, velocity.space);
            AssertRange(velocity.x, 0.05f, 0.2f);
            AssertRange(velocity.y, -0.02f, 0.04f);
            AssertRange(velocity.z, -0.03f, 0.03f);
            AssertConstant(velocity.orbitalX, 0f);
            AssertConstant(velocity.orbitalY, 2f);
            AssertConstant(velocity.orbitalZ, 0f);
            AssertConstant(velocity.radial, -1f);
        }

        [Test]
        public void Drift_AnyWind_WorldSpaceConstants()
        {
            var system = NewLayer();
            ParticleBuilder.Drift(system, new Vector3(0.35f, 0.15f, 0.12f));
            var velocity = system.velocityOverLifetime;
            Assert.IsTrue(velocity.enabled);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, velocity.space);
            AssertConstant(velocity.x, 0.35f);
            AssertConstant(velocity.y, 0.15f);
            AssertConstant(velocity.z, 0.12f);
        }

        [Test]
        public void Collide_NullGround_CollisionStaysDisabled()
        {
            var system = NewLayer();
            ParticleBuilder.Collide(system, null, 0.35f, 0.4f, 0.25f);
            Assert.IsFalse(system.collision.enabled);
        }

        [Test]
        public void Collide_Ground_PlaneCollisionWithDemoRadiusScale()
        {
            var system = NewLayer();
            var ground = new GameObject("Ground").transform;
            ground.SetParent(_root.transform, false);
            ParticleBuilder.Collide(system, ground, 0.35f, 0.4f, 0.25f);
            var collision = system.collision;
            Assert.IsTrue(collision.enabled);
            Assert.AreEqual(ParticleSystemCollisionType.Planes, collision.type);
            Assert.AreEqual(ParticleSystemCollisionMode.Collision3D, collision.mode);
            Assert.AreEqual(1, collision.planeCount);
            Assert.AreEqual(ground, collision.GetPlane(0));
            AssertConstant(collision.bounce, 0.35f);
            AssertConstant(collision.dampen, 0.4f);
            AssertConstant(collision.lifetimeLoss, 0.25f);
            Assert.AreEqual(0.4f, collision.radiusScale, Tolerance);
            Assert.IsFalse(collision.sendCollisionMessages);
        }

        [Test]
        public void Stretch_AnyScales_StretchedWithoutCameraScale()
        {
            var system = NewLayer();
            ParticleBuilder.Stretch(system, 0.035f, 1.2f);
            var renderer = RendererOf(system);
            Assert.AreEqual(ParticleSystemRenderMode.Stretch, renderer.renderMode);
            Assert.AreEqual(0.035f, renderer.velocityScale, Tolerance);
            Assert.AreEqual(1.2f, renderer.lengthScale, Tolerance);
            Assert.AreEqual(0f, renderer.cameraVelocityScale, Tolerance);
        }

        [Test]
        public void Cone_ZeroRadius_ClampedToDemoFloor()
        {
            var system = NewLayer();
            ParticleBuilder.Cone(system, 38f, 0f, Vector3.zero, Vector3.zero);
            var shape = system.shape;
            Assert.AreEqual(ParticleSystemShapeType.Cone, shape.shapeType);
            Assert.AreEqual(38f, shape.angle, Tolerance);
            Assert.Greater(shape.radius, 0f);
            Assert.AreEqual(0.0001f, shape.radius, 0.00001f);
        }

        [Test]
        public void ConeUp_AnyHeight_PointsUpFromHeight()
        {
            var system = NewLayer();
            ParticleBuilder.ConeUp(system, 30f, 0.2f, 1.5f);
            var shape = system.shape;
            Assert.AreEqual(ParticleSystemShapeType.Cone, shape.shapeType);
            Assert.AreEqual(0.2f, shape.radius, Tolerance);
            Assert.AreEqual(1f, shape.radiusThickness, Tolerance);
            AssertVector(new Vector3(0f, 1.5f, 0f), shape.position);
            AssertRotation(new Vector3(-90f, 0f, 0f), shape.rotation);
        }

        [Test]
        public void Ring_AnyRadius_FullCircleLyingFlat()
        {
            var system = NewLayer();
            ParticleBuilder.Ring(system, 4f, 0.1f, 0.2f);
            var shape = system.shape;
            Assert.AreEqual(ParticleSystemShapeType.Circle, shape.shapeType);
            Assert.AreEqual(4f, shape.radius, Tolerance);
            Assert.AreEqual(0.1f, shape.radiusThickness, Tolerance);
            Assert.AreEqual(360f, shape.arc, Tolerance);
            AssertVector(new Vector3(0f, 0.2f, 0f), shape.position);
            AssertRotation(new Vector3(90f, 0f, 0f), shape.rotation);
        }

        [Test]
        public void Hemisphere_AnyRadius_DomeOpensUpward()
        {
            var system = NewLayer();
            ParticleBuilder.Hemisphere(system, 3.2f, new Vector3(0f, 0.2f, 0f));
            var shape = system.shape;
            Assert.AreEqual(ParticleSystemShapeType.Hemisphere, shape.shapeType);
            Assert.AreEqual(3.2f, shape.radius, Tolerance);
            AssertVector(new Vector3(0f, 0.2f, 0f), shape.position);
            AssertRotation(new Vector3(-90f, 0f, 0f), shape.rotation);
        }

        [Test]
        public void Box_AnySize_ScaledWithFullRandomDirection()
        {
            var system = NewLayer();
            ParticleBuilder.Box(system, new Vector3(38f, 5f, 28f), new Vector3(0f, 2.6f, 2f));
            var shape = system.shape;
            Assert.AreEqual(ParticleSystemShapeType.Box, shape.shapeType);
            AssertVector(new Vector3(38f, 5f, 28f), shape.scale);
            AssertVector(new Vector3(0f, 2.6f, 2f), shape.position);
            Assert.AreEqual(1f, shape.randomDirectionAmount, Tolerance);
        }

        [Test]
        public void Burst_AnyCount_SetsSingleBurstAtTimeZero()
        {
            var system = NewLayer();
            ParticleBuilder.Burst(system, 16);
            var emission = system.emission;
            Assert.IsTrue(emission.enabled);
            AssertConstant(emission.rateOverTime, 0f);
            Assert.AreEqual(1, emission.burstCount);
            var burst = emission.GetBurst(0);
            Assert.AreEqual(0f, burst.time, Tolerance);
            Assert.AreEqual(16f, burst.count.constant, Tolerance);
        }

        [Test]
        public void Burst_CountAboveShortRange_ClampedToShortMax()
        {
            var system = NewLayer();
            ParticleBuilder.Burst(system, 100000);
            Assert.AreEqual(32767f, system.emission.GetBurst(0).count.constant, Tolerance);
        }

        [Test]
        public void Burst_NegativeCount_ClampedToZero()
        {
            var system = NewLayer();
            ParticleBuilder.Burst(system, -5);
            Assert.AreEqual(0f, system.emission.GetBurst(0).count.constant, Tolerance);
        }

        [Test]
        public void SubOnCollision_ChildLayer_SpawnsOnCollisionInheritingNothing()
        {
            var parent = NewLayer();
            var child = ParticleBuilder.Layer(parent.transform, "Child", null, 8, 1f);
            ParticleBuilder.SubOnCollision(parent, child);
            var sub = parent.subEmitters;
            Assert.IsTrue(sub.enabled);
            Assert.AreEqual(1, sub.subEmittersCount);
            Assert.AreEqual(child, sub.GetSubEmitterSystem(0));
            Assert.AreEqual(ParticleSystemSubEmitterType.Collision, sub.GetSubEmitterType(0));
            Assert.AreEqual(ParticleSystemSubEmitterProperties.InheritNothing, sub.GetSubEmitterProperties(0));
        }

        [Test]
        public void Flames_NullMaterial_ReturnsNullAndBuildsNothing()
        {
            Assert.IsNull(ParticleBuilder.Flames(_root.transform, Vector3.zero, 1f, null));
            Assert.AreEqual(0, _root.transform.childCount);
        }

        [Test]
        public void Flames_ScaleTwo_MatchesDemoValues()
        {
            var system = ParticleBuilder.Flames(_root.transform, Vector3.zero, 2f, NewMaterial());
            var main = system.main;
            Assert.AreEqual(140, main.maxParticles);
            Assert.IsTrue(main.loop);
            Assert.IsTrue(main.prewarm);
            Assert.AreEqual(1f, main.duration, Tolerance);
            AssertConstant(system.emission.rateOverTime, 68f);
            AssertRange(main.startLifetime, 0.42f, 0.85f);
            AssertRange(main.startSpeed, 0.9f, 2.5f);
            AssertRange(main.startSize, 0.64f, 1.36f);
            AssertRange(main.startRotation, 0f, Mathf.PI * 2f);
            AssertRange(system.rotationOverLifetime.z, -1.6f, 1.6f);
            Assert.AreEqual(ParticleSystemGradientMode.Color, main.startColor.mode);
            AssertColor(new Color(1f, 0.72f, 0.38f, 1f), main.startColor.color);
            AssertConstant(main.gravityModifier, -0.1f);
            Assert.AreEqual(9f, system.shape.angle, Tolerance);
            Assert.AreEqual(0.4f, system.shape.radius, Tolerance);
            AssertRotation(new Vector3(-90f, 0f, 0f), system.shape.rotation);
            Assert.IsTrue(system.colorOverLifetime.enabled);
            Assert.AreEqual(0.55f, system.sizeOverLifetime.size.Evaluate(0f), Tolerance);
            Assert.AreEqual(1f, system.sizeOverLifetime.size.Evaluate(0.3f), Tolerance);
            Assert.AreEqual(0.12f, system.sizeOverLifetime.size.Evaluate(1f), Tolerance);
            AssertConstant(system.noise.strength, 0.64f);
            Assert.AreEqual(1.4f, system.noise.frequency, Tolerance);
            AssertConstant(system.noise.scrollSpeed, 0.6f);
            var renderer = RendererOf(system);
            Assert.AreEqual(0.6f, renderer.maxParticleSize, Tolerance);
            Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
            Assert.AreEqual(ParticleSystemRenderMode.Billboard, renderer.renderMode);
            Assert.AreEqual(ParticleSystemSortMode.None, renderer.sortMode);
        }

        [Test]
        public void Flames_TinyScale_KeepsDemoConeRadiusFloor()
        {
            var system = ParticleBuilder.Flames(_root.transform, Vector3.zero, 0.01f, NewMaterial());
            Assert.AreEqual(0.01f, system.shape.radius, Tolerance);
            Assert.AreEqual(1, system.main.maxParticles);
        }

        [Test]
        public void Flames_AnyPosition_PlacedInWorldAndActive()
        {
            _root.transform.position = new Vector3(10f, 0f, 0f);
            var system = ParticleBuilder.Flames(_root.transform, new Vector3(1f, 2f, 3f), 1f, NewMaterial());
            Assert.AreEqual(_root.transform, system.transform.parent);
            AssertVector(new Vector3(1f, 2f, 3f), system.transform.position);
            Assert.IsTrue(system.gameObject.activeSelf);
            Assert.IsTrue(system.main.playOnAwake);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, system.main.simulationSpace);
        }

        [Test]
        public void Embers_NullMaterial_ReturnsNullAndBuildsNothing()
        {
            Assert.IsNull(ParticleBuilder.Embers(_root.transform, Vector3.zero, 1f, 6f, 0.3f, 1.4f, Vector3.zero, null));
            Assert.AreEqual(0, _root.transform.childCount);
        }

        [Test]
        public void Embers_NoWindAndNoCapacity_StillAirSizedForRate()
        {
            var system = ParticleBuilder.Embers(_root.transform, Vector3.zero, 1f, 50f, 0.3f, 1f, Vector3.zero, NewMaterial());
            Assert.AreEqual(170, system.main.maxParticles);
            Assert.IsFalse(system.velocityOverLifetime.enabled);
        }

        [Test]
        public void Embers_DemoArguments_MatchDemoValues()
        {
            var system = ParticleBuilder.Embers(_root.transform, Vector3.zero, 1.1f, 12f, 1.615f, 2.1f, new Vector3(0.35f, 0.15f, 0.12f), NewMaterial(), 220);
            var main = system.main;
            Assert.AreEqual(220, main.maxParticles);
            Assert.IsTrue(main.loop);
            Assert.IsTrue(main.prewarm);
            Assert.AreEqual(2f, main.duration, Tolerance);
            AssertConstant(system.emission.rateOverTime, 12f);
            AssertRange(main.startLifetime, 1.6f, 3.4f);
            AssertRange(main.startSpeed, 1.05f, 3.57f);
            AssertRange(main.startSize, 0.033f, 0.0825f);
            Assert.AreEqual(ParticleSystemGradientMode.TwoColors, main.startColor.mode);
            AssertColor(new Color(1f, 0.66f, 0.26f, 1f), main.startColor.colorMin);
            AssertColor(new Color(1f, 0.36f, 0.08f, 1f), main.startColor.colorMax);
            AssertConstant(main.gravityModifier, -0.06f);
            Assert.AreEqual(24f, system.shape.angle, Tolerance);
            Assert.AreEqual(1.615f, system.shape.radius, Tolerance);
            Assert.IsFalse(system.rotationOverLifetime.enabled);
            Assert.IsFalse(system.sizeOverLifetime.enabled);
            Assert.IsTrue(system.colorOverLifetime.enabled);
            AssertConstant(system.noise.strength, 0.9f);
            Assert.AreEqual(0.7f, system.noise.frequency, Tolerance);
            AssertConstant(system.noise.scrollSpeed, 0.6f);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, system.velocityOverLifetime.space);
            AssertConstant(system.velocityOverLifetime.x, 0.35f);
            AssertConstant(system.velocityOverLifetime.y, 0.15f);
            AssertConstant(system.velocityOverLifetime.z, 0.12f);
            var renderer = RendererOf(system);
            Assert.AreEqual(0.6f, renderer.maxParticleSize, Tolerance);
            Assert.AreEqual(ParticleSystemRenderMode.Stretch, renderer.renderMode);
            Assert.AreEqual(0.06f, renderer.velocityScale, Tolerance);
            Assert.AreEqual(1.6f, renderer.lengthScale, Tolerance);
            Assert.AreEqual(ParticleSystemSortMode.None, renderer.sortMode);
        }

        [Test]
        public void Smoke_NullMaterial_ReturnsNullAndBuildsNothing()
        {
            Assert.IsNull(ParticleBuilder.Smoke(_root.transform, Vector3.zero, 1f, 3.2f, Color.gray, Vector3.zero, null));
            Assert.AreEqual(0, _root.transform.childCount);
        }

        [Test]
        public void Smoke_NoWindAndNoCapacity_StillAirSizedForRate()
        {
            var system = ParticleBuilder.Smoke(_root.transform, Vector3.zero, 1f, 20f, Color.gray, Vector3.zero, NewMaterial());
            Assert.AreEqual(140, system.main.maxParticles);
            Assert.IsFalse(system.velocityOverLifetime.enabled);
        }

        [Test]
        public void Smoke_DemoArguments_MatchDemoValues()
        {
            var color = new Color(0.12f, 0.085f, 0.065f, 0.55f);
            var system = ParticleBuilder.Smoke(_root.transform, Vector3.zero, 1.6f, 3.2f, color, new Vector3(0.45f, 0f, 0.15f), NewMaterial(), 70);
            var main = system.main;
            Assert.AreEqual(70, main.maxParticles);
            Assert.IsTrue(main.loop);
            Assert.IsTrue(main.prewarm);
            Assert.AreEqual(4f, main.duration, Tolerance);
            AssertConstant(system.emission.rateOverTime, 3.2f);
            AssertRange(main.startLifetime, 4f, 7f);
            AssertRange(main.startSpeed, 0.56f, 1.28f);
            AssertRange(main.startSize, 1.28f, 2.4f);
            AssertRange(main.startRotation, 0f, Mathf.PI * 2f);
            AssertRange(system.rotationOverLifetime.z, -0.35f, 0.35f);
            Assert.AreEqual(ParticleSystemGradientMode.Color, main.startColor.mode);
            AssertColor(color, main.startColor.color);
            AssertConstant(main.gravityModifier, -0.02f);
            Assert.AreEqual(12f, system.shape.angle, Tolerance);
            Assert.AreEqual(0.48f, system.shape.radius, Tolerance);
            Assert.IsTrue(system.colorOverLifetime.enabled);
            Assert.AreEqual(0.55f, system.sizeOverLifetime.size.Evaluate(0f), Tolerance);
            Assert.AreEqual(1.4f, system.sizeOverLifetime.size.Evaluate(0.3f), Tolerance);
            Assert.AreEqual(2.4f, system.sizeOverLifetime.size.Evaluate(1f), Tolerance);
            AssertConstant(system.noise.strength, 0.25f);
            Assert.AreEqual(0.35f, system.noise.frequency, Tolerance);
            AssertConstant(system.noise.scrollSpeed, 0.6f);
            AssertConstant(system.velocityOverLifetime.x, 0.45f);
            AssertConstant(system.velocityOverLifetime.y, 0f);
            AssertConstant(system.velocityOverLifetime.z, 0.15f);
            var renderer = RendererOf(system);
            Assert.AreEqual(ParticleSystemRenderMode.Billboard, renderer.renderMode);
            Assert.AreEqual(ParticleSystemSortMode.Distance, renderer.sortMode);
        }

        private Transform NewRoot()
        {
            return ParticleBuilder.Root(_root.transform, "Effect");
        }

        private ParticleSystem NewLayer()
        {
            return ParticleBuilder.Layer(NewRoot(), "Layer", null, 32, 1f);
        }

        private Material NewMaterial()
        {
            _material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            return _material;
        }

        private static ParticleSystemRenderer RendererOf(ParticleSystem system)
        {
            return system.GetComponent<ParticleSystemRenderer>();
        }

        private static void AssertConstant(ParticleSystem.MinMaxCurve curve, float value)
        {
            Assert.AreEqual(ParticleSystemCurveMode.Constant, curve.mode);
            Assert.AreEqual(value, curve.constant, Tolerance);
        }

        private static void AssertRange(ParticleSystem.MinMaxCurve curve, float min, float max)
        {
            Assert.AreEqual(ParticleSystemCurveMode.TwoConstants, curve.mode);
            Assert.AreEqual(min, curve.constantMin, Tolerance);
            Assert.AreEqual(max, curve.constantMax, Tolerance);
        }

        private static void AssertKey(Keyframe key, float time, float value, float outTangent)
        {
            Assert.AreEqual(time, key.time, Tolerance);
            Assert.AreEqual(value, key.value, Tolerance);
            Assert.AreEqual(0f, key.inTangent, Tolerance);
            Assert.AreEqual(outTangent, key.outTangent, Tolerance);
        }

        private static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, Tolerance);
            Assert.AreEqual(expected.g, actual.g, Tolerance);
            Assert.AreEqual(expected.b, actual.b, Tolerance);
            Assert.AreEqual(expected.a, actual.a, Tolerance);
        }

        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance);
            Assert.AreEqual(expected.y, actual.y, Tolerance);
            Assert.AreEqual(expected.z, actual.z, Tolerance);
        }

        private static void AssertRotation(Vector3 expected, Vector3 actual)
        {
            Assert.Less(Quaternion.Angle(Quaternion.Euler(expected), Quaternion.Euler(actual)), 0.01f);
        }

        [Test]
        public void Spin_ZeroAfterAPositiveSpin_TurnsRotationOff()
        {
            var system = NewLayer();
            ParticleBuilder.Spin(system, 1.6f);
            ParticleBuilder.Spin(system, 0f);
            Assert.IsFalse(system.rotationOverLifetime.enabled);
            AssertConstant(system.rotationOverLifetime.z, 0f);
        }

        [Test]
        public void Spin_NaN_TurnsRotationOff()
        {
            var system = NewLayer();
            ParticleBuilder.Spin(system, 1.6f);
            ParticleBuilder.Spin(system, float.NaN);
            Assert.IsFalse(system.rotationOverLifetime.enabled);
        }
    }
}
