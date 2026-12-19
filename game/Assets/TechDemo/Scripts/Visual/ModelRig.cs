using PatrickGamedev.Core.Animation;
using UnityEngine;
using UnityEngine.Rendering;

namespace TechDemo
{
    [DisallowMultipleComponent]
    public sealed class ModelRig : MonoBehaviour
    {
        private Animator _animator;
        private Renderer[] _renderers;
        private Transform[] _bones;
        private ModelPaint _paint;
        private Transform _hips;
        private Transform _head;
        private Transform _leftUpperArm;
        private Transform _leftLowerArm;
        private Transform _leftHand;
        private int _hipsIndex = -1;
        private bool _cached;

        internal Animator Animator => _animator;

        internal Transform Hips => _hips;

        internal Transform Head => _head;

        internal Transform LeftUpperArm => _leftUpperArm;

        internal Transform LeftLowerArm => _leftLowerArm;

        internal Transform LeftHand => _leftHand;

        internal int HipsIndex => _hipsIndex;

        internal Renderer[] Renderers => _renderers;

        internal Transform[] Bones => _bones;

        internal ModelPaint Paint => _paint;

        internal ClipPlayer Player { get; set; }

        internal Transform Prop { get; set; }

        internal Transform ArmProp { get; set; }

        internal void Cache(uint renderingLayers, ModelTone tone)
        {
            if (_cached)
            {
                return;
            }
            _cached = true;
            _animator = GetComponent<Animator>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _bones = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < _renderers.Length; i++)
            {
                var renderer = _renderers[i];
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                renderer.renderingLayerMask = renderingLayers;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                var skinned = renderer as SkinnedMeshRenderer;
                if (skinned != null)
                {
                    skinned.updateWhenOffscreen = false;
                    skinned.skinnedMotionVectors = false;
                }
            }
            if (tone != null)
            {
                tone.Paint(_renderers);
            }
            _paint = new ModelPaint(_renderers);
            if (_animator != null && _animator.isHuman)
            {
                _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
                _head = _animator.GetBoneTransform(HumanBodyBones.Head);
                _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                _leftLowerArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
                _hipsIndex = System.Array.IndexOf(_bones, _hips);
            }
        }

        internal void Attach(Renderer extra)
        {
            if (extra == null || _renderers == null)
            {
                return;
            }
            var grown = new Renderer[_renderers.Length + 1];
            System.Array.Copy(_renderers, grown, _renderers.Length);
            grown[_renderers.Length] = extra;
            _renderers = grown;
        }

        internal void SetShown(bool shown)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].enabled != shown)
                {
                    _renderers[i].enabled = shown;
                }
            }
        }

        private void OnDestroy()
        {
            if (Player != null)
            {
                Player.Dispose();
                Player = null;
            }
        }
    }
}
