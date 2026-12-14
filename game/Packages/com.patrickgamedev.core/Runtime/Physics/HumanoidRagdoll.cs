using UnityEngine;

namespace PatrickGamedev.Core
{
    public sealed class HumanoidRagdoll : IRagdoll
    {
        public const int PartCount = 11;
        public const int Pelvis = 0;
        public const int Torso = 1;
        public const int Head = 2;

        private static readonly HumanBodyBones[] PartBones =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Spine,
            HumanBodyBones.Head,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm
        };

        private static readonly int[] Parents = { -1, 0, 1, 0, 3, 0, 5, 1, 7, 1, 9 };

        private readonly Rigidbody[] _bodies = new Rigidbody[PartCount];
        private readonly Collider[] _colliders = new Collider[PartCount];
        private readonly CharacterJoint[] _joints = new CharacterJoint[PartCount];
        private readonly HumanBodyBones[] _bones = new HumanBodyBones[PartCount];
        private RagdollState _state = RagdollState.Animated;
        private RigidbodyInterpolation _interpolation = RigidbodyInterpolation.None;

        private HumanoidRagdoll()
        {
        }

        public int BodyCount => PartCount;

        public RagdollState State => _state;

        public bool Simulating => _state == RagdollState.Simulating;

        public bool Frozen => _state == RagdollState.Frozen;

        public bool Animated => _state == RagdollState.Animated;

        public Rigidbody PelvisBody => _bodies[Pelvis];

        public Vector3 Center => _bodies[Pelvis].position;

        public float TotalMass
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < PartCount; i++)
                {
                    total += _bodies[i].mass;
                }
                return total;
            }
        }

        public Rigidbody Body(int part)
        {
            return part >= 0 && part < PartCount ? _bodies[part] : null;
        }

        public Collider PartCollider(int part)
        {
            return part >= 0 && part < PartCount ? _colliders[part] : null;
        }

        public CharacterJoint Joint(int part)
        {
            return part >= 0 && part < PartCount ? _joints[part] : null;
        }

        public HumanBodyBones PartBone(int part)
        {
            return part >= 0 && part < PartCount ? _bones[part] : HumanBodyBones.LastBone;
        }

        public static int ParentOf(int part)
        {
            return part >= 0 && part < PartCount ? Parents[part] : -1;
        }

        public static HumanBodyBones DefaultBone(int part)
        {
            return part >= 0 && part < PartCount ? PartBones[part] : HumanBodyBones.LastBone;
        }

        public static bool CanBuild(HumanoidBoneMap bones)
        {
            return bones != null && bones.Complete;
        }

        public static HumanoidRagdoll Build(Transform root, HumanoidBoneMap bones, RagdollSettings settings)
        {
            if (root == null || !CanBuild(bones))
            {
                return null;
            }
            var ragdoll = new HumanoidRagdoll();
            ragdoll._interpolation = settings.Interpolate ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            var leftArm = bones[HumanBodyBones.LeftUpperArm].position;
            var rightArm = bones[HumanBodyBones.RightUpperArm].position;
            var up = root.up;
            var right = rightArm - leftArm;
            right -= up * Vector3.Dot(right, up);
            right = right.sqrMagnitude > 0.000001f ? right.normalized : root.right;
            var forward = Vector3.Cross(right, up).normalized;
            float shareTotal = 0f;
            for (int i = 0; i < PartCount; i++)
            {
                ragdoll._bones[i] = i == Torso ? bones.TorsoBone : PartBones[i];
                shareTotal += MassShare(ragdoll._bones[i]);
            }
            for (int i = 0; i < PartCount; i++)
            {
                var bone = bones[ragdoll._bones[i]];
                var body = Upsert<Rigidbody>(bone.gameObject);
                body.mass = settings.TotalMass * MassShare(ragdoll._bones[i]) / shareTotal;
                body.linearDamping = settings.LinearDamping;
                body.angularDamping = settings.AngularDamping;
                body.maxDepenetrationVelocity = settings.MaxDepenetration;
                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;
                ragdoll._bodies[i] = body;
                bone.gameObject.layer = settings.Layer;
            }
            ragdoll._colliders[Pelvis] = PelvisBox(bones, settings.Material);
            ragdoll._colliders[Torso] = TorsoBox(bones, settings.Material);
            ragdoll._colliders[Head] = HeadSphere(bones, up, settings.Material);
            ragdoll._colliders[3] = Limb(bones[HumanBodyBones.LeftUpperLeg], bones[HumanBodyBones.LeftLowerLeg].position, Limit(HumanBodyBones.LeftUpperLeg).RadiusShare, settings.Material);
            ragdoll._colliders[4] = Limb(bones[HumanBodyBones.LeftLowerLeg], Extend(bones[HumanBodyBones.LeftLowerLeg].position, bones[HumanBodyBones.LeftFoot].position, 1.1f), Limit(HumanBodyBones.LeftLowerLeg).RadiusShare, settings.Material);
            ragdoll._colliders[5] = Limb(bones[HumanBodyBones.RightUpperLeg], bones[HumanBodyBones.RightLowerLeg].position, Limit(HumanBodyBones.RightUpperLeg).RadiusShare, settings.Material);
            ragdoll._colliders[6] = Limb(bones[HumanBodyBones.RightLowerLeg], Extend(bones[HumanBodyBones.RightLowerLeg].position, bones[HumanBodyBones.RightFoot].position, 1.1f), Limit(HumanBodyBones.RightLowerLeg).RadiusShare, settings.Material);
            ragdoll._colliders[7] = Limb(bones[HumanBodyBones.LeftUpperArm], bones[HumanBodyBones.LeftLowerArm].position, Limit(HumanBodyBones.LeftUpperArm).RadiusShare, settings.Material);
            ragdoll._colliders[8] = Limb(bones[HumanBodyBones.LeftLowerArm], Extend(bones[HumanBodyBones.LeftLowerArm].position, bones[HumanBodyBones.LeftHand].position, 1.3f), Limit(HumanBodyBones.LeftLowerArm).RadiusShare, settings.Material);
            ragdoll._colliders[9] = Limb(bones[HumanBodyBones.RightUpperArm], bones[HumanBodyBones.RightLowerArm].position, Limit(HumanBodyBones.RightUpperArm).RadiusShare, settings.Material);
            ragdoll._colliders[10] = Limb(bones[HumanBodyBones.RightLowerArm], Extend(bones[HumanBodyBones.RightLowerArm].position, bones[HumanBodyBones.RightHand].position, 1.3f), Limit(HumanBodyBones.RightLowerArm).RadiusShare, settings.Material);
            for (int i = 1; i < PartCount; i++)
            {
                var limit = Limit(ragdoll._bones[i]);
                var body = ragdoll._bodies[i];
                var joint = Upsert<CharacterJoint>(body.gameObject);
                joint.connectedBody = ragdoll._bodies[Parents[i]];
                joint.autoConfigureConnectedAnchor = true;
                joint.anchor = Vector3.zero;
                joint.axis = SnapAxis(body.transform.InverseTransformDirection(WorldAxis(limit.TwistAxis, right, up, forward)));
                joint.swingAxis = SnapAxis(body.transform.InverseTransformDirection(WorldAxis(limit.SwingAxis, right, up, forward)));
                joint.lowTwistLimit = new SoftJointLimit { limit = limit.LowTwist };
                joint.highTwistLimit = new SoftJointLimit { limit = limit.HighTwist };
                joint.swing1Limit = new SoftJointLimit { limit = limit.Swing1 };
                joint.swing2Limit = new SoftJointLimit { limit = limit.Swing2 };
                joint.enableProjection = true;
                joint.enableCollision = false;
                ragdoll._joints[i] = joint;
            }
            ragdoll.SetAnimated();
            return ragdoll;
        }

        public static float MassShare(HumanBodyBones bone)
        {
            switch (bone)
            {
                case HumanBodyBones.Hips:
                    return 0.18f;
                case HumanBodyBones.Spine:
                case HumanBodyBones.Chest:
                case HumanBodyBones.UpperChest:
                    return 0.26f;
                case HumanBodyBones.Head:
                    return 0.08f;
                case HumanBodyBones.LeftUpperLeg:
                case HumanBodyBones.RightUpperLeg:
                    return 0.105f;
                case HumanBodyBones.LeftLowerLeg:
                case HumanBodyBones.RightLowerLeg:
                    return 0.065f;
                case HumanBodyBones.LeftUpperArm:
                case HumanBodyBones.RightUpperArm:
                    return 0.035f;
                case HumanBodyBones.LeftLowerArm:
                case HumanBodyBones.RightLowerArm:
                    return 0.025f;
                default:
                    return 0f;
            }
        }

        public static RagdollLimit Limit(HumanBodyBones bone)
        {
            switch (bone)
            {
                case HumanBodyBones.Spine:
                case HumanBodyBones.Chest:
                case HumanBodyBones.UpperChest:
                    return new RagdollLimit(RagdollAxis.Right, RagdollAxis.Forward, -20f, 20f, 10f, 10f, 0f);
                case HumanBodyBones.Head:
                    return new RagdollLimit(RagdollAxis.Right, RagdollAxis.Forward, -40f, 25f, 25f, 20f, 0f);
                case HumanBodyBones.LeftUpperLeg:
                case HumanBodyBones.RightUpperLeg:
                    return new RagdollLimit(RagdollAxis.Right, RagdollAxis.Forward, -20f, 70f, 30f, 10f, 0.3f);
                case HumanBodyBones.LeftLowerLeg:
                case HumanBodyBones.RightLowerLeg:
                    return new RagdollLimit(RagdollAxis.Right, RagdollAxis.Forward, -80f, 0f, 0f, 0f, 0.25f);
                case HumanBodyBones.LeftUpperArm:
                    return new RagdollLimit(RagdollAxis.Up, RagdollAxis.Forward, -70f, 10f, 50f, 20f, 0.25f);
                case HumanBodyBones.RightUpperArm:
                    return new RagdollLimit(RagdollAxis.Down, RagdollAxis.Forward, -70f, 10f, 50f, 20f, 0.25f);
                case HumanBodyBones.LeftLowerArm:
                    return new RagdollLimit(RagdollAxis.Forward, RagdollAxis.Up, -90f, 0f, 0f, 0f, 0.2f);
                case HumanBodyBones.RightLowerArm:
                    return new RagdollLimit(RagdollAxis.Back, RagdollAxis.Up, -90f, 0f, 0f, 0f, 0.2f);
                default:
                    return new RagdollLimit(RagdollAxis.Right, RagdollAxis.Forward, 0f, 0f, 0f, 0f, 0f);
            }
        }

        public static Vector3 SnapAxis(Vector3 direction)
        {
            float x = Mathf.Abs(direction.x);
            float y = Mathf.Abs(direction.y);
            float z = Mathf.Abs(direction.z);
            if (x >= y && x >= z)
            {
                return new Vector3(direction.x >= 0f ? 1f : -1f, 0f, 0f);
            }
            if (y >= z)
            {
                return new Vector3(0f, direction.y >= 0f ? 1f : -1f, 0f);
            }
            return new Vector3(0f, 0f, direction.z >= 0f ? 1f : -1f);
        }

        public static Vector3 WorldAxis(RagdollAxis axis, Vector3 right, Vector3 up, Vector3 forward)
        {
            switch (axis)
            {
                case RagdollAxis.Left:
                    return -right;
                case RagdollAxis.Up:
                    return up;
                case RagdollAxis.Down:
                    return -up;
                case RagdollAxis.Forward:
                    return forward;
                case RagdollAxis.Back:
                    return -forward;
                default:
                    return right;
            }
        }

        public static Vector3 Extend(Vector3 from, Vector3 to, float factor)
        {
            return from + (to - from) * factor;
        }

        public void SetAnimated()
        {
            for (int i = 0; i < PartCount; i++)
            {
                _bodies[i].isKinematic = true;
                _bodies[i].interpolation = RigidbodyInterpolation.None;
                _bodies[i].detectCollisions = false;
                _colliders[i].enabled = false;
            }
            _state = RagdollState.Animated;
        }

        public void Simulate(Vector3 velocity)
        {
            for (int i = 0; i < PartCount; i++)
            {
                _colliders[i].enabled = true;
                _bodies[i].detectCollisions = true;
                _bodies[i].isKinematic = false;
                _bodies[i].interpolation = _interpolation;
            }
            IgnoreSelf();
            for (int i = 0; i < PartCount; i++)
            {
                _bodies[i].linearVelocity = velocity;
                _bodies[i].angularVelocity = Vector3.zero;
                _bodies[i].WakeUp();
            }
            _state = RagdollState.Simulating;
        }

        public void AddVelocity(int part, Vector3 change)
        {
            if (_state != RagdollState.Simulating || part < 0 || part >= PartCount)
            {
                return;
            }
            _bodies[part].AddForce(change, ForceMode.VelocityChange);
        }

        public void AddVelocityAll(Vector3 change)
        {
            if (_state != RagdollState.Simulating)
            {
                return;
            }
            for (int i = 0; i < PartCount; i++)
            {
                _bodies[i].AddForce(change, ForceMode.VelocityChange);
            }
        }

        public void Freeze()
        {
            Freeze(true);
        }

        public void Freeze(bool keepColliders)
        {
            for (int i = 0; i < PartCount; i++)
            {
                if (!_bodies[i].isKinematic)
                {
                    _bodies[i].linearVelocity = Vector3.zero;
                    _bodies[i].angularVelocity = Vector3.zero;
                }
                _bodies[i].isKinematic = true;
                _bodies[i].interpolation = RigidbodyInterpolation.None;
                _colliders[i].enabled = keepColliders;
                _bodies[i].detectCollisions = keepColliders;
            }
            _state = RagdollState.Frozen;
        }

        public float MaxSpeed()
        {
            float fastest = 0f;
            for (int i = 0; i < PartCount; i++)
            {
                if (_bodies[i].isKinematic)
                {
                    continue;
                }
                float speed = _bodies[i].linearVelocity.sqrMagnitude;
                if (speed > fastest)
                {
                    fastest = speed;
                }
            }
            return Mathf.Sqrt(fastest);
        }

        public bool Resting(float speed)
        {
            if (_state != RagdollState.Simulating)
            {
                return true;
            }
            float limit = speed * speed;
            for (int i = 0; i < PartCount; i++)
            {
                var body = _bodies[i];
                if (!body.IsSleeping() && body.linearVelocity.sqrMagnitude > limit)
                {
                    return false;
                }
            }
            return true;
        }

        private void IgnoreSelf()
        {
            for (int a = 0; a < PartCount; a++)
            {
                for (int b = a + 1; b < PartCount; b++)
                {
                    Physics.IgnoreCollision(_colliders[a], _colliders[b], true);
                }
            }
        }

        private static T Upsert<T>(GameObject host) where T : Component
        {
            return host.TryGetComponent<T>(out var found) ? found : host.AddComponent<T>();
        }

        private static Collider PelvisBox(HumanoidBoneMap bones, PhysicsMaterial material)
        {
            var hips = bones[HumanBodyBones.Hips];
            var box = Upsert<BoxCollider>(hips.gameObject);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bounds.Encapsulate(hips.InverseTransformPoint(bones[HumanBodyBones.LeftUpperLeg].position));
            bounds.Encapsulate(hips.InverseTransformPoint(bones[HumanBodyBones.RightUpperLeg].position));
            bounds.Encapsulate(hips.InverseTransformPoint(bones[HumanBodyBones.Spine].position));
            Pad(ref bounds, 0.6f, 0.25f);
            box.center = bounds.center;
            box.size = bounds.size;
            box.sharedMaterial = material;
            return box;
        }

        private static Collider TorsoBox(HumanoidBoneMap bones, PhysicsMaterial material)
        {
            var torso = bones.Torso;
            var box = Upsert<BoxCollider>(torso.gameObject);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            var top = bones.Has(HumanBodyBones.Neck) ? bones[HumanBodyBones.Neck].position : bones[HumanBodyBones.Head].position;
            bounds.Encapsulate(torso.InverseTransformPoint(top));
            bounds.Encapsulate(torso.InverseTransformPoint(Vector3.Lerp(bones[HumanBodyBones.LeftUpperArm].position, top, 0.3f)));
            bounds.Encapsulate(torso.InverseTransformPoint(Vector3.Lerp(bones[HumanBodyBones.RightUpperArm].position, top, 0.3f)));
            if (!ReferenceEquals(torso, bones[HumanBodyBones.Spine]))
            {
                bounds.Encapsulate(torso.InverseTransformPoint(Vector3.Lerp(torso.position, bones[HumanBodyBones.Spine].position, 0.6f)));
            }
            Pad(ref bounds, 0.55f, 0.1f);
            box.center = bounds.center;
            box.size = bounds.size;
            box.sharedMaterial = material;
            return box;
        }

        private static Collider HeadSphere(HumanoidBoneMap bones, Vector3 up, PhysicsMaterial material)
        {
            var head = bones[HumanBodyBones.Head];
            var sphere = Upsert<SphereCollider>(head.gameObject);
            float reach = Vector3.Distance(head.position, bones.Torso.position);
            float radius = Mathf.Clamp(reach * 0.32f, 0.07f, 0.16f);
            float scale = Mathf.Max(0.0001f, head.lossyScale.x);
            sphere.radius = radius / scale;
            sphere.center = head.InverseTransformPoint(head.position + up * (radius * 0.8f));
            sphere.sharedMaterial = material;
            return sphere;
        }

        private static Collider Limb(Transform bone, Vector3 end, float radiusShare, PhysicsMaterial material)
        {
            var capsule = Upsert<CapsuleCollider>(bone.gameObject);
            var local = bone.InverseTransformPoint(end);
            var axis = SnapAxis(local);
            float length = Mathf.Abs(Vector3.Dot(local, axis));
            capsule.direction = axis.x != 0f ? 0 : (axis.y != 0f ? 1 : 2);
            capsule.center = axis * (Vector3.Dot(local, axis) * 0.5f);
            capsule.height = length;
            capsule.radius = Mathf.Max(0.0001f, length * radiusShare);
            capsule.sharedMaterial = material;
            return capsule;
        }

        private static void Pad(ref Bounds bounds, float thickness, float pad)
        {
            var size = bounds.size;
            float span = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float least = span * thickness;
            size.x = Mathf.Max(size.x + span * pad, least);
            size.y = Mathf.Max(size.y + span * pad, least);
            size.z = Mathf.Max(size.z + span * pad, least);
            bounds.size = size;
        }
    }
}
