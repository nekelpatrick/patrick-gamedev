using UnityEngine;

namespace TechDemo
{
    public sealed class ModelPose
    {
        private readonly Vector3[] _positions;
        private readonly Quaternion[] _rotations;

        public ModelPose(Vector3[] positions, Quaternion[] rotations)
        {
            _positions = positions;
            _rotations = rotations;
        }

        public int Count => _positions.Length;

        public Vector3 Position(int index)
        {
            return _positions[index];
        }

        public Quaternion Rotation(int index)
        {
            return _rotations[index];
        }

        public static ModelPose Capture(Transform[] bones)
        {
            var positions = new Vector3[bones.Length];
            var rotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                positions[i] = bones[i].localPosition;
                rotations[i] = bones[i].localRotation;
            }
            return new ModelPose(positions, rotations);
        }

        public void Apply(Transform[] bones)
        {
            int count = Mathf.Min(bones.Length, _positions.Length);
            for (int i = 1; i < count; i++)
            {
                bones[i].SetLocalPositionAndRotation(_positions[i], _rotations[i]);
            }
        }

        public void Blend(Transform[] bones, float weight)
        {
            if (weight >= 1f)
            {
                return;
            }
            if (weight <= 0f)
            {
                Apply(bones);
                return;
            }
            int count = Mathf.Min(bones.Length, _positions.Length);
            for (int i = 1; i < count; i++)
            {
                var bone = bones[i];
                bone.GetLocalPositionAndRotation(out var position, out var rotation);
                bone.SetLocalPositionAndRotation(Vector3.LerpUnclamped(_positions[i], position, weight), Quaternion.SlerpUnclamped(_rotations[i], rotation, weight));
            }
        }

        public void Shift(int index, Vector3 localPosition)
        {
            if (index > 0 && index < _positions.Length)
            {
                _positions[index] = localPosition;
            }
        }
    }
}
