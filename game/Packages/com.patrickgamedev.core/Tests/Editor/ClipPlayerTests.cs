using System.Collections.Generic;
using NUnit.Framework;
using PatrickGamedev.Core.Animation;
using UnityEngine;

namespace PatrickGamedev.Core.Tests
{
    public class ClipPlayerTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<ClipPlayer> _players = new List<ClipPlayer>();
        private Transform _bone;

        [TearDown]
        public void Clean()
        {
            for (int i = 0; i < _players.Count; i++)
            {
                _players[i].Dispose();
            }
            _players.Clear();
            for (int i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null)
                {
                    Object.DestroyImmediate(_made[i]);
                }
            }
            _made.Clear();
        }

        [Test]
        public void ClipPlayer_Play_FadesTheMixerToTheTarget()
        {
            var player = Make(Slide("idle", 0f), Slide("walk", 2f));
            player.Play(0, 0f);
            Assert.AreEqual(1f, player.MixerWeight(0));
            player.Play(1, 0.2f);
            player.Tick(0.1f);
            Assert.AreEqual(0.5f, player.MixerWeight(1), 1e-4f);
            Assert.AreEqual(0.5f, player.MixerWeight(0), 1e-4f);
            player.Tick(0.2f);
            Assert.AreEqual(1f, player.MixerWeight(1));
            Assert.AreEqual(0f, player.MixerWeight(0));
            Assert.AreEqual(1, player.Current);
        }

        [Test]
        public void ClipPlayer_Evaluate_PosesTheAnimatedBone()
        {
            var player = Make(Slide("slide", 2f));
            player.Play(0, 0f);
            player.Evaluate(0.5f);
            player.Evaluate(0f);
            Assert.AreEqual(0.5f, player.TimeOf(0), 1e-4f);
            Assert.AreEqual(1f, _bone.localPosition.x, 0.02f, "the clip did not move the bone");
        }

        [Test]
        public void ClipPlayer_Restart_RewindsTheClip()
        {
            var player = Make(Slide("idle", 0f), Slide("strike", 1f));
            player.Play(1, 0f);
            player.Evaluate(0.4f);
            Assert.Greater(player.TimeOf(1), 0.3f);
            player.Play(1, 0f, true);
            Assert.AreEqual(0f, player.TimeOf(1), 1e-5f);
            player.Seek(1, 0.25f);
            Assert.AreEqual(0.25f, player.TimeOf(1), 1e-5f);
        }

        [Test]
        public void ClipPlayer_Speed_ScalesTheClipClock()
        {
            var player = Make(Slide("walk", 1f));
            player.Play(0, 0f);
            player.SetSpeed(0, 2f);
            player.Evaluate(0.25f);
            Assert.AreEqual(0.5f, player.TimeOf(0), 1e-4f);
            Assert.AreEqual(2f, player.SpeedOf(0), 1e-5f);
        }

        [Test]
        public void ClipPlayer_EmptySlot_RefusesToPlay()
        {
            var player = Make(Slide("idle", 0f), null);
            Assert.IsFalse(player.Has(1));
            Assert.IsFalse(player.Play(1, 0.1f));
            Assert.AreEqual(ClipPlayer.NoSlot, player.Current);
        }

        [Test]
        public void ClipPlayer_IndexOf_FindsAClipByName()
        {
            var player = Make(Slide("idle", 0f), Slide("run", 3f));
            Assert.AreEqual(1, player.IndexOf("run"));
            Assert.AreEqual(ClipPlayer.NoSlot, player.IndexOf("swim"));
        }

        [Test]
        public void ClipPlayer_Overlay_NeedsAClipAndClampsItsWeight()
        {
            var player = MakeWithOverlay(new[] { Slide("idle", 0f) }, new[] { Slide("flinch", -1f) });
            player.OverlayWeight = 0.7f;
            Assert.AreEqual(0f, player.OverlayWeight, "an overlay without a clip took weight");
            Assert.IsTrue(player.PlayOverlay(0, true));
            player.OverlayWeight = 3f;
            Assert.AreEqual(1f, player.OverlayWeight);
            player.OverlayWeight = -1f;
            Assert.AreEqual(0f, player.OverlayWeight);
            Assert.IsFalse(player.PlayOverlay(1, true));
        }

        [Test]
        public void ClipPlayer_OverlayMaskExcludesABone_BaseLayerKeepsIt()
        {
            var mask = new AvatarMask();
            _made.Add(mask);
            mask.transformCount = 1;
            mask.SetTransformPath(0, "Bone");
            mask.SetTransformActive(0, false);
            var player = MakeMasked(new[] { Slide("idle", 0f) }, new[] { Slide("flinch", 2f) }, mask);
            Assert.AreSame(mask, player.OverlayMask);
            player.Play(0, 0f);
            Assert.IsTrue(player.PlayOverlay(0, true));
            player.OverlayWeight = 1f;
            player.Evaluate(0f);
            player.Evaluate(0.5f);
            player.Evaluate(0f);
            Assert.AreEqual(0f, _bone.localPosition.x, 0.02f, "the masked overlay still moved the bone");
        }

        [Test]
        public void ClipPlayer_OverlayWithoutMask_OverridesTheBone()
        {
            var player = MakeWithOverlay(new[] { Slide("idle", 0f) }, new[] { Slide("flinch", 2f) });
            Assert.IsNull(player.OverlayMask);
            player.Play(0, 0f);
            Assert.IsTrue(player.PlayOverlay(0, true));
            player.OverlayWeight = 1f;
            player.Evaluate(0f);
            player.Evaluate(0.5f);
            player.Evaluate(0f);
            Assert.AreEqual(1f, _bone.localPosition.x, 0.02f, "the full overlay did not move the bone");
        }

        [Test]
        public void ClipPlayer_Dispose_InvalidatesTheGraph()
        {
            var player = Make(Slide("idle", 0f));
            Assert.IsTrue(player.Valid);
            player.Dispose();
            Assert.IsFalse(player.Valid);
            Assert.IsFalse(player.Play(0, 0f));
            player.Dispose();
        }

        [Test]
        public void ClipPlayer_PauseAndResume_TrackPlaying()
        {
            var player = Make(Slide("idle", 0f));
            Assert.IsTrue(player.Playing);
            player.Pause();
            Assert.IsFalse(player.Playing);
            player.Resume();
            Assert.IsTrue(player.Playing);
        }

        private ClipPlayer Make(params AnimationClip[] clips)
        {
            return MakeWithOverlay(clips, null);
        }

        private ClipPlayer MakeWithOverlay(AnimationClip[] clips, AnimationClip[] overlays)
        {
            return MakeMasked(clips, overlays, null);
        }

        private ClipPlayer MakeMasked(AnimationClip[] clips, AnimationClip[] overlays, AvatarMask mask)
        {
            var host = new GameObject("Clip Player Probe");
            _made.Add(host);
            var bone = new GameObject("Bone");
            bone.transform.SetParent(host.transform, false);
            _bone = bone.transform;
            var animator = host.AddComponent<Animator>();
            animator.applyRootMotion = false;
            var player = new ClipPlayer(animator, clips, overlays, mask, "Clip Player Probe");
            _players.Add(player);
            return player;
        }

        private AnimationClip Slide(string clipName, float reach)
        {
            var clip = new AnimationClip();
            clip.name = clipName;
            clip.SetCurve("Bone", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, reach));
            _made.Add(clip);
            return clip;
        }
    }
}
