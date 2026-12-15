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
        private int _hipsIndex = -1;
        private bool _cached;

        internal Animator Animator => _animator;

        internal Transform Hips => _hips;

        internal Transform Head => _head;

        internal int HipsIndex => _hipsIndex;

        internal Renderer[] Renderers => _renderers;

        internal Transform[] Bones => _bones;

        internal ModelPaint Paint => _paint;

        internal ClipPlayer Player { get; set; }

        internal Transform Prop { get; set; }

        internal Transform ArmProp { get; set; }

        internal void Cache(uint renderingLayers)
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
            _paint = new ModelPaint(_renderers);
            if (_animator != null && _animator.isHuman)
            {
                _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
                _head = _animator.GetBoneTransform(HumanBodyBones.Head);
                _hipsIndex = System.Array.IndexOf(_bones, _hips);
            }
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
