using PatrickGamedev.Core;
using UnityEngine;

namespace TechDemo
{
    internal sealed class FxPool
    {
        private const float GroundLift = 0.03f;
        private const float LiftBelow = 0.15f;

        private readonly Transform[] _roots;
        private readonly ParticleSystem[][] _layers;
        private readonly Transform[][] _layerTransforms;
        private readonly int[] _counts;
        private readonly bool[] _grounded;
        private readonly FxOrient _orient;
        private readonly float _liftTo;
        private readonly bool _resize;
        private readonly SeededRandom _random;
        private int _cursor;

        public FxPool(Transform prototype, int[] counts, bool[] grounded, int size, FxOrient orient, float liftTo, bool resize, SeededRandom random)
        {
            prototype.gameObject.SetActive(true);
            size = Mathf.Max(1, size);
            var layerCount = prototype.childCount;
            _roots = new Transform[size];
            _layers = new ParticleSystem[size][];
            _layerTransforms = new Transform[size][];
            _counts = counts;
            _grounded = grounded;
            _orient = orient;
            _liftTo = liftTo;
            _resize = resize;
            _random = random;
            for (var n = 0; n < size; n++)
            {
                var root = n == 0 ? prototype : Object.Instantiate(prototype.gameObject, prototype.parent).transform;
                root.name = prototype.name;
                var layers = new ParticleSystem[layerCount];
                var transforms = new Transform[layerCount];
                for (var i = 0; i < layerCount; i++)
                {
                    transforms[i] = root.GetChild(i);
                    layers[i] = transforms[i].GetComponent<ParticleSystem>();
                }

                _roots[n] = root;
                _layers[n] = layers;
                _layerTransforms[n] = transforms;
            }
        }

        public void Play(Vector3 position, Vector3 direction, float scale)
        {
            var index = Pick();
            if (_liftTo > 0f && position.y < LiftBelow)
            {
                position.y = _liftTo;
            }

            var flat = FlatRotation(direction);
            var rotation = Quaternion.identity;
            if (_orient == FxOrient.Full)
            {
                rotation = FullRotation(direction);
            }
            else if (_orient == FxOrient.Flat)
            {
                rotation = flat;
            }

            var s = Mathf.Clamp(scale, 0.05f, 12f);
            var size = _resize ? s : 1f;
            var root = _roots[index];
            root.SetPositionAndRotation(position, rotation);
            root.localScale = new Vector3(size, size, size);
            var countScale = Mathf.Clamp(Mathf.Sqrt(s), 0.45f, 2.6f);
            var layers = _layers[index];
            var transforms = _layerTransforms[index];
            for (var i = 0; i < layers.Length; i++)
            {
                var system = layers[i];
                if (_grounded[i])
                {
                    transforms[i].SetPositionAndRotation(new Vector3(position.x, GroundLift, position.z), flat);
                }

                if (_counts[i] > 0)
                {
                    if (!system.isPlaying)
                    {
                        system.Play(true);
                    }

                    system.Emit(Mathf.Max(1, Mathf.RoundToInt(_counts[i] * countScale)));
                }
                else
                {
                    if (system.isEmitting)
                    {
                        system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }

                    system.Play(true);
                }
            }
        }

        private int Pick()
        {
            var count = _roots.Length;
            for (var n = 0; n < count; n++)
            {
                var index = (_cursor + n) % count;
                if (Idle(index))
                {
                    _cursor = (index + 1) % count;
                    return index;
                }
            }

            var next = _cursor;
            _cursor = (_cursor + 1) % count;
            return next;
        }

        private bool Idle(int index)
        {
            var layers = _layers[index];
            for (var i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                if (layer.particleCount > 0 || (_counts[i] <= 0 && layer.isEmitting))
                {
                    return false;
                }
            }

            return true;
        }

        private Quaternion FlatRotation(Vector3 direction)
        {
            var flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0004f)
            {
                return Quaternion.Euler(0f, _random.Range(0f, 360f), 0f);
            }

            return Quaternion.LookRotation(flat.normalized, Vector3.up);
        }

        private static Quaternion FullRotation(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.000001f)
            {
                return Quaternion.identity;
            }

            direction.Normalize();
            return Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > 0.98f ? Vector3.forward : Vector3.up);
        }
    }
}
