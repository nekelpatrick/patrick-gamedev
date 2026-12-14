using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PatrickGamedev.Core.Animation
{
    public sealed class ClipPlayer : IDisposable
    {
        public const int NoSlot = ClipCrossfade.NoSlot;

        private const string OutputName = "Clips";

        private readonly AnimationClip[] _sources;
        private readonly AnimationClip[] _overlaySources;
        private readonly AnimationClipPlayable[] _clips;
        private readonly AnimationClipPlayable[] _overlays;
        private readonly ClipCrossfade _fade;
        private readonly AvatarMask _overlayMask;
        private PlayableGraph _graph;
        private AnimationLayerMixerPlayable _layers;
        private AnimationMixerPlayable _base;
        private AnimationMixerPlayable _overlay;
        private int _overlaySlot = NoSlot;
        private float _overlayWeight;
        private bool _weightsDirty;
        private bool _playing;

        public ClipPlayer(Animator animator, AnimationClip[] clips, AnimationClip[] overlays, string graphName)
            : this(animator, clips, overlays, null, graphName)
        {
        }

        public ClipPlayer(Animator animator, AnimationClip[] clips, AnimationClip[] overlays, AvatarMask overlayMask, string graphName)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator));
            }
            if (clips == null || clips.Length == 0)
            {
                throw new ArgumentException("a clip player needs at least one clip slot", nameof(clips));
            }
            _sources = (AnimationClip[])clips.Clone();
            _overlaySources = overlays != null ? (AnimationClip[])overlays.Clone() : Array.Empty<AnimationClip>();
            _clips = new AnimationClipPlayable[_sources.Length];
            _overlays = new AnimationClipPlayable[_overlaySources.Length];
            _fade = new ClipCrossfade(_sources.Length);
            _graph = PlayableGraph.Create(string.IsNullOrEmpty(graphName) ? OutputName : graphName);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _layers = AnimationLayerMixerPlayable.Create(_graph, 2, false);
            _base = AnimationMixerPlayable.Create(_graph, _sources.Length);
            _graph.Connect(_base, 0, _layers, 0);
            _layers.SetInputWeight(0, 1f);
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] == null)
                {
                    continue;
                }
                _clips[i] = AnimationClipPlayable.Create(_graph, _sources[i]);
                _graph.Connect(_clips[i], 0, _base, i);
                _base.SetInputWeight(i, 0f);
            }
            _overlayMask = overlayMask;
            if (_overlayMask != null)
            {
                _layers.SetLayerMaskFromAvatarMask(1, _overlayMask);
            }
            if (_overlaySources.Length > 0)
            {
                _overlay = AnimationMixerPlayable.Create(_graph, _overlaySources.Length);
                _graph.Connect(_overlay, 0, _layers, 1);
                for (int i = 0; i < _overlaySources.Length; i++)
                {
                    if (_overlaySources[i] == null)
                    {
                        continue;
                    }
                    _overlays[i] = AnimationClipPlayable.Create(_graph, _overlaySources[i]);
                    _graph.Connect(_overlays[i], 0, _overlay, i);
                    _overlay.SetInputWeight(i, 0f);
                }
            }
            _layers.SetInputWeight(1, 0f);
            var output = AnimationPlayableOutput.Create(_graph, OutputName, animator);
            output.SetSourcePlayable(_layers);
            _graph.Play();
            _playing = true;
        }

        public int Count => _sources.Length;

        public int OverlayCount => _overlaySources.Length;

        public int Current => _fade.Target;

        public bool Fading => _fade.Fading;

        public bool Valid => _graph.IsValid();

        public bool Playing => _playing && _graph.IsValid();

        public int OverlaySlot => _overlaySlot;

        public AvatarMask OverlayMask => _overlayMask;

        public float OverlayWeight
        {
            get => _overlayWeight;
            set
            {
                float weight = value < 0f ? 0f : (value > 1f ? 1f : value);
                if (_overlaySlot == NoSlot)
                {
                    weight = 0f;
                }
                if (weight == _overlayWeight)
                {
                    return;
                }
                _overlayWeight = weight;
                if (_graph.IsValid())
                {
                    _layers.SetInputWeight(1, weight);
                }
            }
        }

        public bool Has(int slot)
        {
            return slot >= 0 && slot < _sources.Length && _sources[slot] != null;
        }

        public bool HasOverlay(int slot)
        {
            return slot >= 0 && slot < _overlaySources.Length && _overlaySources[slot] != null;
        }

        public AnimationClip Clip(int slot)
        {
            return slot >= 0 && slot < _sources.Length ? _sources[slot] : null;
        }

        public int IndexOf(string clipName)
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null && string.Equals(_sources[i].name, clipName, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return NoSlot;
        }

        public float Weight(int slot)
        {
            return _fade.Weight(slot);
        }

        public float MixerWeight(int slot)
        {
            if (!_graph.IsValid() || slot < 0 || slot >= _sources.Length)
            {
                return 0f;
            }
            return _base.GetInputWeight(slot);
        }

        public float Length(int slot)
        {
            return Has(slot) ? _sources[slot].length : 0f;
        }

        public bool Play(int slot, float fadeSeconds)
        {
            return Play(slot, fadeSeconds, false);
        }

        public bool Play(int slot, float fadeSeconds, bool restart)
        {
            if (!Has(slot) || !_graph.IsValid())
            {
                return false;
            }
            if (restart)
            {
                _clips[slot].SetTime(0.0);
                _clips[slot].SetDone(false);
            }
            if (_fade.FadeTo(slot, fadeSeconds))
            {
                _weightsDirty = true;
                WriteWeights();
            }
            return true;
        }

        public void SetSpeed(int slot, float speed)
        {
            if (Has(slot) && _graph.IsValid())
            {
                _clips[slot].SetSpeed(speed);
            }
        }

        public float SpeedOf(int slot)
        {
            return Has(slot) && _graph.IsValid() ? (float)_clips[slot].GetSpeed() : 0f;
        }

        public float TimeOf(int slot)
        {
            return Has(slot) && _graph.IsValid() ? (float)_clips[slot].GetTime() : 0f;
        }

        public void Seek(int slot, float seconds)
        {
            if (Has(slot) && _graph.IsValid())
            {
                _clips[slot].SetTime(seconds > 0f ? seconds : 0f);
            }
        }

        public bool PlayOverlay(int slot, bool restart)
        {
            if (!HasOverlay(slot) || !_graph.IsValid())
            {
                return false;
            }
            if (slot != _overlaySlot)
            {
                for (int i = 0; i < _overlays.Length; i++)
                {
                    if (_overlaySources[i] != null)
                    {
                        _overlay.SetInputWeight(i, i == slot ? 1f : 0f);
                    }
                }
                _overlaySlot = slot;
            }
            if (restart)
            {
                _overlays[slot].SetTime(0.0);
                _overlays[slot].SetDone(false);
            }
            return true;
        }

        public void SetOverlaySpeed(int slot, float speed)
        {
            if (HasOverlay(slot) && _graph.IsValid())
            {
                _overlays[slot].SetSpeed(speed);
            }
        }

        public float OverlayTimeOf(int slot)
        {
            return HasOverlay(slot) && _graph.IsValid() ? (float)_overlays[slot].GetTime() : 0f;
        }

        public float OverlayLength(int slot)
        {
            return HasOverlay(slot) ? _overlaySources[slot].length : 0f;
        }

        public void Tick(float deltaTime)
        {
            if (_fade.Step(deltaTime))
            {
                _weightsDirty = true;
            }
            WriteWeights();
        }

        public void Evaluate(float deltaTime)
        {
            if (_graph.IsValid())
            {
                _graph.Evaluate(deltaTime > 0f ? deltaTime : 0f);
            }
        }

        public void Pause()
        {
            if (_playing && _graph.IsValid())
            {
                _graph.Stop();
            }
            _playing = false;
        }

        public void Resume()
        {
            if (!_playing && _graph.IsValid())
            {
                _graph.Play();
                _playing = true;
            }
        }

        public void Dispose()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
            _playing = false;
        }

        private void WriteWeights()
        {
            if (!_weightsDirty || !_graph.IsValid())
            {
                return;
            }
            _weightsDirty = false;
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null)
                {
                    _base.SetInputWeight(i, _fade.Weight(i));
                }
            }
        }
    }
}
